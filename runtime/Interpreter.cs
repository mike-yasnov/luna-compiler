using System;
using System.Collections.Generic;

namespace Lab1
{
    // Служебное исключение для возврата значения из функции (ЛР5).
    // Пробрасывает результат наверх по дереву исполнения сквозь тело функции.
    public class ReturnException : Exception
    {
        public object? Value { get; }

        public ReturnException(object? value)
        {
            Value = value;
        }
    }

    // Значение-функция: хранит объявление. Замыкается на глобальную область видимости.
    public class LunaFunction
    {
        public FunctionStatement Declaration { get; }

        public LunaFunction(FunctionStatement declaration)
        {
            Declaration = declaration;
        }

        public int Arity => Declaration.Parameters.Count;

        public override string ToString() => $"<функция {Declaration.Name}>";
    }

    // Интерпретатор: прямой обход AST-дерева (Tree-Walk Interpreter). ЛР4/5/7.
    public class Interpreter
    {
        private readonly Environment globals = new();
        private Environment environment;

        public Interpreter()
        {
            environment = globals;
        }

        // Точка входа: исполнить программу
        public void Interpret(List<Statement> statements)
        {
            // Hoisting функций (ЛР5): регистрируем все функции верхнего уровня заранее,
            // чтобы поддержать вызовы до объявления, рекурсию и взаимные вызовы.
            foreach (Statement stmt in statements)
            {
                if (stmt is FunctionStatement fn)
                {
                    globals.Define(fn.Name, new LunaFunction(fn));
                }
            }

            foreach (Statement stmt in statements)
            {
                Execute(stmt);
            }
        }

        // ==================== Исполнение инструкций ====================

        private void Execute(Statement stmt)
        {
            switch (stmt)
            {
                case VarStatement s:
                    object? initValue = s.Initializer != null ? Evaluate(s.Initializer) : null;
                    environment.Define(s.Name, initValue);
                    break;

                case AssignStatement s:
                    environment.Assign(s.Name, Evaluate(s.Value));
                    break;

                case PrintStatement s:
                    Console.WriteLine(Stringify(Evaluate(s.Expression)));
                    break;

                case ExpressionStatement s:
                    Evaluate(s.Expression);
                    break;

                case IfStatement s:
                    if (IsTruthy(Evaluate(s.Condition)))
                        Execute(s.ThenBranch);
                    else if (s.ElseBranch != null)
                        Execute(s.ElseBranch);
                    break;

                case WhileStatement s:
                    while (IsTruthy(Evaluate(s.Condition)))
                        Execute(s.Body);
                    break;

                case BlockStatement s:
                    ExecuteBlock(s.Statements, new Environment(environment));
                    break;

                case FunctionStatement s:
                    environment.Define(s.Name, new LunaFunction(s));
                    break;

                case ReturnStatement s:
                    object? returnValue = s.Value != null ? Evaluate(s.Value) : null;
                    throw new ReturnException(returnValue);

                case IndexAssignStatement s:
                    ExecuteIndexAssign(s);
                    break;
            }
        }

        // Исполнить блок в отдельной области видимости (восстанавливаем окружение даже при return)
        private void ExecuteBlock(List<Statement> statements, Environment blockEnv)
        {
            Environment previous = environment;
            environment = blockEnv;
            try
            {
                foreach (Statement stmt in statements)
                {
                    Execute(stmt);
                }
            }
            finally
            {
                environment = previous;
            }
        }

        // arr[i] = value;  (ЛР7)
        private void ExecuteIndexAssign(IndexAssignStatement stmt)
        {
            object? target = Evaluate(stmt.Target);
            if (target is not List<object?> list)
            {
                throw new RuntimeError($"Индексировать можно только массив, получено {TypeOf(target)}");
            }

            int index = ToIndex(Evaluate(stmt.Index));
            if (index < 0 || index >= list.Count)
            {
                throw new RuntimeError($"Индекс {index} вне границ массива (размер {list.Count})");
            }

            list[index] = Evaluate(stmt.Value);
        }

        // ==================== Вызов функции (ЛР5) ====================

        private object? CallFunction(LunaFunction function, List<object?> arguments)
        {
            FunctionStatement decl = function.Declaration;

            if (arguments.Count != decl.Parameters.Count)
            {
                throw new RuntimeError(
                    $"Функция '{decl.Name}' ожидает {decl.Parameters.Count} аргумент(ов), " +
                    $"передано {arguments.Count}");
            }

            // Изолированный кадр вызова: родитель — globals (нет утечки локальных переменных
            // вызывающего кода; видны только параметры, глобальные переменные и функции).
            Environment frame = new Environment(globals);
            for (int i = 0; i < decl.Parameters.Count; i++)
            {
                frame.Define(decl.Parameters[i], arguments[i]);
            }

            Environment previous = environment;
            environment = frame;
            try
            {
                foreach (Statement stmt in decl.Body)
                {
                    Execute(stmt);
                }
            }
            catch (ReturnException ret)
            {
                return ret.Value;
            }
            finally
            {
                environment = previous;
            }

            // Функция без явного return возвращает null
            return null;
        }

        // ==================== Вычисление выражений ====================

        private object? Evaluate(Expression expr)
        {
            switch (expr)
            {
                case NumberExpression e:
                    return e.Value;

                case BooleanExpression e:
                    return e.Value;

                case StringExpression e:
                    return e.Value;

                case IdentifierExpression e:
                    return environment.Get(e.Name);

                case UnaryExpression e:
                    return EvaluateUnary(e);

                case BinaryExpression e:
                    return EvaluateBinary(e);

                case CallExpression e:
                    return EvaluateCall(e);

                case ArrayExpression e:
                    List<object?> array = new List<object?>();
                    foreach (Expression element in e.Elements)
                    {
                        array.Add(Evaluate(element));
                    }
                    return array;

                case IndexExpression e:
                    return EvaluateIndex(e);

                default:
                    throw new RuntimeError("Неизвестный тип выражения");
            }
        }

        private object? EvaluateUnary(UnaryExpression expr)
        {
            object? operand = Evaluate(expr.Operand);

            return expr.Operator switch
            {
                TokenType.MINUS => -ToNumber(operand),
                TokenType.EXCL => (object)!ToBool(operand),
                _ => throw new RuntimeError($"Неизвестный унарный оператор {expr.Operator}")
            };
        }

        private object? EvaluateBinary(BinaryExpression expr)
        {
            // Ленивые логические операторы (ЛР4): правый операнд вычисляется
            // только когда результат ещё не определён левым (короткое замыкание).
            if (expr.Operator == TokenType.AND)
            {
                if (!ToBool(Evaluate(expr.Left)))
                    return false;
                return ToBool(Evaluate(expr.Right));
            }
            if (expr.Operator == TokenType.OR)
            {
                if (ToBool(Evaluate(expr.Left)))
                    return true;
                return ToBool(Evaluate(expr.Right));
            }

            object? left = Evaluate(expr.Left);
            object? right = Evaluate(expr.Right);

            switch (expr.Operator)
            {
                case TokenType.PLUS:
                    // Конкатенация строк, если хотя бы один операнд — строка; иначе сложение чисел
                    if (left is string || right is string)
                        return Stringify(left) + Stringify(right);
                    return ToNumber(left) + ToNumber(right);

                case TokenType.MINUS:
                    return ToNumber(left) - ToNumber(right);

                case TokenType.STAR:
                    return ToNumber(left) * ToNumber(right);

                case TokenType.SLASH:
                    double divisor = ToNumber(right);
                    if (divisor == 0)
                        throw new RuntimeError("Деление на ноль");
                    return ToNumber(left) / divisor;

                case TokenType.LT:
                    return ToNumber(left) < ToNumber(right);
                case TokenType.GT:
                    return ToNumber(left) > ToNumber(right);
                case TokenType.LTEQ:
                    return ToNumber(left) <= ToNumber(right);
                case TokenType.CTEQ:
                    return ToNumber(left) >= ToNumber(right);

                case TokenType.EQEQ:
                    return AreEqual(left, right);
                case TokenType.NEQ:
                    return !AreEqual(left, right);

                default:
                    throw new RuntimeError($"Неизвестный бинарный оператор {expr.Operator}");
            }
        }

        private object? EvaluateCall(CallExpression expr)
        {
            object? callee = environment.Get(expr.Callee);
            if (callee is not LunaFunction function)
            {
                throw new RuntimeError($"'{expr.Callee}' не является функцией");
            }

            List<object?> arguments = new List<object?>();
            foreach (Expression arg in expr.Arguments)
            {
                arguments.Add(Evaluate(arg));
            }

            return CallFunction(function, arguments);
        }

        private object? EvaluateIndex(IndexExpression expr)
        {
            object? target = Evaluate(expr.Target);
            if (target is not List<object?> list)
            {
                throw new RuntimeError($"Индексировать можно только массив, получено {TypeOf(target)}");
            }

            int index = ToIndex(Evaluate(expr.Index));
            if (index < 0 || index >= list.Count)
            {
                throw new RuntimeError($"Индекс {index} вне границ массива (размер {list.Count})");
            }

            return list[index];
        }

        // ==================== Вспомогательные функции ====================

        private static double ToNumber(object? value)
        {
            if (value is double d) return d;
            throw new RuntimeError($"Ожидалось число, получено {TypeOf(value)}");
        }

        private static bool ToBool(object? value)
        {
            if (value is bool b) return b;
            throw new RuntimeError($"Ожидалось boolean, получено {TypeOf(value)}");
        }

        private static int ToIndex(object? value)
        {
            return (int)ToNumber(value);
        }

        private static bool IsTruthy(object? value)
        {
            if (value is bool b) return b;
            throw new RuntimeError($"Условие должно быть boolean, получено {TypeOf(value)}");
        }

        private static bool AreEqual(object? a, object? b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.Equals(b);
        }

        // Строковое представление значения для вывода (print)
        public static string Stringify(object? value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case bool b:
                    return b ? "true" : "false";
                case double d:
                    if (d == Math.Floor(d) && !double.IsInfinity(d))
                        return ((long)d).ToString();
                    return d.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case string s:
                    return s;
                case List<object?> list:
                    List<string> parts = new List<string>();
                    foreach (object? item in list)
                    {
                        parts.Add(Stringify(item));
                    }
                    return "[" + string.Join(", ", parts) + "]";
                default:
                    return value.ToString() ?? "";
            }
        }

        private static string TypeOf(object? value)
        {
            return value switch
            {
                double => "number",
                bool => "boolean",
                string => "string",
                List<object?> => "array",
                LunaFunction => "function",
                null => "null",
                _ => "unknown"
            };
        }
    }
}
