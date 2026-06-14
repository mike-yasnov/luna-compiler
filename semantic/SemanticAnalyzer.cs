using System;
using System.Collections.Generic;

namespace Lab1
{
    // Типы данных в языке
    public enum VarType
    {
        Number,
        Boolean,
        String,
        Array,      // массив (ЛР7)
        Unknown
    }

    public class SemanticError
    {
        public string Message { get; }

        public SemanticError(string message)
        {
            Message = message;
        }

        public override string ToString() => Message;
    }

    public class SemanticAnalyzer
    {
        // Стек областей видимости: каждая область — словарь имя → тип
        private readonly Stack<Dictionary<string, VarType>> scopes = new();
        private readonly List<SemanticError> errors = new();

        // Объявленные функции: имя → количество параметров (арность) (ЛР5)
        private readonly Dictionary<string, int> functions = new();

        public List<SemanticError> Analyze(List<Statement> statements)
        {
            errors.Clear();
            scopes.Clear();
            functions.Clear();
            PushScope();

            // Пред-проход: регистрируем все функции верхнего уровня,
            // чтобы поддержать вызовы до объявления, рекурсию и взаимные вызовы.
            foreach (Statement stmt in statements)
            {
                if (stmt is FunctionStatement fn)
                {
                    RegisterFunction(fn);
                }
            }

            foreach (Statement stmt in statements)
            {
                AnalyzeStatement(stmt);
            }

            PopScope();
            return new List<SemanticError>(errors);
        }

        private void RegisterFunction(FunctionStatement fn)
        {
            if (functions.ContainsKey(fn.Name))
            {
                Error($"Функция '{fn.Name}' уже объявлена");
            }
            functions[fn.Name] = fn.Parameters.Count;
        }

        private void PushScope()
        {
            scopes.Push(new Dictionary<string, VarType>());
        }

        private void PopScope()
        {
            scopes.Pop();
        }

        // Поиск переменной во всех областях видимости (от внутренней к внешней)
        private bool TryResolve(string name, out VarType type)
        {
            foreach (var scope in scopes)
            {
                if (scope.TryGetValue(name, out type))
                    return true;
            }
            type = VarType.Unknown;
            return false;
        }

        // Объявлена ли переменная в текущей (самой внутренней) области?
        private bool IsDeclaredInCurrentScope(string name)
        {
            return scopes.Peek().ContainsKey(name);
        }

        private void Declare(string name, VarType type)
        {
            scopes.Peek()[name] = type;
        }

        private void Error(string message)
        {
            errors.Add(new SemanticError(message));
        }

        private static string TypeName(VarType type)
        {
            return type switch
            {
                VarType.Number => "number",
                VarType.Boolean => "boolean",
                VarType.String => "string",
                VarType.Array => "array",
                _ => "unknown"
            };
        }

        // ==================== Анализ инструкций ====================

        private void AnalyzeStatement(Statement stmt)
        {
            switch (stmt)
            {
                case VarStatement s:
                    AnalyzeVarDeclaration(s);
                    break;
                case AssignStatement s:
                    AnalyzeAssignment(s);
                    break;
                case PrintStatement s:
                    AnalyzeExpression(s.Expression);
                    break;
                case IfStatement s:
                    AnalyzeIf(s);
                    break;
                case WhileStatement s:
                    AnalyzeWhile(s);
                    break;
                case BlockStatement s:
                    AnalyzeBlock(s);
                    break;
                case FunctionStatement s:
                    AnalyzeFunction(s);
                    break;
                case ReturnStatement s:
                    if (s.Value != null)
                        AnalyzeExpression(s.Value);
                    break;
                case ExpressionStatement s:
                    AnalyzeExpression(s.Expression);
                    break;
                case IndexAssignStatement s:
                    AnalyzeIndexAssign(s);
                    break;
            }
        }

        // Анализ объявления функции: новая область видимости, параметры как Unknown (ЛР5)
        private void AnalyzeFunction(FunctionStatement stmt)
        {
            // На случай вложенных функций — регистрируем имя, если оно ещё не известно.
            if (!functions.ContainsKey(stmt.Name))
            {
                functions[stmt.Name] = stmt.Parameters.Count;
            }

            PushScope();
            foreach (string param in stmt.Parameters)
            {
                // Типы параметров статически неизвестны — прагматично считаем Unknown.
                Declare(param, VarType.Unknown);
            }
            foreach (Statement inner in stmt.Body)
            {
                AnalyzeStatement(inner);
            }
            PopScope();
        }

        // Анализ записи по индексу: arr[i] = value;  (ЛР7)
        private void AnalyzeIndexAssign(IndexAssignStatement stmt)
        {
            VarType targetType = AnalyzeExpression(stmt.Target);
            if (targetType != VarType.Unknown && targetType != VarType.Array)
            {
                Error($"Индексировать можно только массив, получено {TypeName(targetType)}");
            }

            VarType indexType = AnalyzeExpression(stmt.Index);
            if (indexType != VarType.Unknown && indexType != VarType.Number)
            {
                Error($"Индекс массива должен быть number, получено {TypeName(indexType)}");
            }

            AnalyzeExpression(stmt.Value);
        }

        private void AnalyzeVarDeclaration(VarStatement stmt)
        {
            if (IsDeclaredInCurrentScope(stmt.Name))
            {
                Error($"Переменная '{stmt.Name}' уже объявлена в текущей области видимости");
            }

            VarType type = VarType.Unknown;
            if (stmt.Initializer != null)
            {
                type = AnalyzeExpression(stmt.Initializer);
            }

            Declare(stmt.Name, type);
        }

        private void AnalyzeAssignment(AssignStatement stmt)
        {
            if (!TryResolve(stmt.Name, out VarType declaredType))
            {
                Error($"Присваивание необъявленной переменной '{stmt.Name}'");
                return;
            }

            VarType valueType = AnalyzeExpression(stmt.Value);

            if (declaredType != VarType.Unknown && valueType != VarType.Unknown && declaredType != valueType)
            {
                Error($"Несовместимые типы при присваивании переменной '{stmt.Name}': " +
                      $"ожидается {TypeName(declaredType)}, получено {TypeName(valueType)}");
            }
        }

        private void AnalyzeIf(IfStatement stmt)
        {
            VarType condType = AnalyzeExpression(stmt.Condition);
            if (condType != VarType.Unknown && condType != VarType.Boolean)
            {
                Error($"Условие в 'if' должно быть boolean, получено {TypeName(condType)}");
            }

            AnalyzeStatement(stmt.ThenBranch);
            if (stmt.ElseBranch != null)
            {
                AnalyzeStatement(stmt.ElseBranch);
            }
        }

        private void AnalyzeWhile(WhileStatement stmt)
        {
            VarType condType = AnalyzeExpression(stmt.Condition);
            if (condType != VarType.Unknown && condType != VarType.Boolean)
            {
                Error($"Условие в 'while' должно быть boolean, получено {TypeName(condType)}");
            }

            AnalyzeStatement(stmt.Body);
        }

        private void AnalyzeBlock(BlockStatement stmt)
        {
            PushScope();
            foreach (Statement inner in stmt.Statements)
            {
                AnalyzeStatement(inner);
            }
            PopScope();
        }

        // ==================== Анализ выражений ====================
        // Возвращает вычисленный тип выражения

        private VarType AnalyzeExpression(Expression expr)
        {
            switch (expr)
            {
                case NumberExpression:
                    return VarType.Number;

                case BooleanExpression:
                    return VarType.Boolean;

                case StringExpression:
                    return VarType.String;

                case IdentifierExpression e:
                    if (!TryResolve(e.Name, out VarType type))
                    {
                        Error($"Использование необъявленной переменной '{e.Name}'");
                        return VarType.Unknown;
                    }
                    return type;

                case UnaryExpression e:
                    return AnalyzeUnary(e);

                case BinaryExpression e:
                    return AnalyzeBinary(e);

                case CallExpression e:
                    return AnalyzeCall(e);

                case ArrayExpression e:
                    foreach (Expression el in e.Elements)
                        AnalyzeExpression(el);
                    return VarType.Array;

                case IndexExpression e:
                    return AnalyzeIndex(e);

                default:
                    return VarType.Unknown;
            }
        }

        // Анализ вызова функции (ЛР5): объявленность + арность. Результат прагматично Unknown.
        private VarType AnalyzeCall(CallExpression expr)
        {
            foreach (Expression arg in expr.Arguments)
            {
                AnalyzeExpression(arg);
            }

            if (!functions.TryGetValue(expr.Callee, out int arity))
            {
                Error($"Вызов необъявленной функции '{expr.Callee}'");
            }
            else if (arity != expr.Arguments.Count)
            {
                Error($"Функция '{expr.Callee}' ожидает {arity} аргумент(ов), " +
                      $"передано {expr.Arguments.Count}");
            }

            // Тип возвращаемого значения статически не выводим — Unknown.
            return VarType.Unknown;
        }

        // Анализ чтения по индексу (ЛР7): индекс должен быть number, тип элемента — Unknown.
        private VarType AnalyzeIndex(IndexExpression expr)
        {
            VarType targetType = AnalyzeExpression(expr.Target);
            if (targetType != VarType.Unknown && targetType != VarType.Array)
            {
                Error($"Индексировать можно только массив, получено {TypeName(targetType)}");
            }

            VarType indexType = AnalyzeExpression(expr.Index);
            if (indexType != VarType.Unknown && indexType != VarType.Number)
            {
                Error($"Индекс массива должен быть number, получено {TypeName(indexType)}");
            }

            return VarType.Unknown;
        }

        private VarType AnalyzeUnary(UnaryExpression expr)
        {
            VarType operandType = AnalyzeExpression(expr.Operand);

            switch (expr.Operator)
            {
                case TokenType.MINUS:
                    if (operandType != VarType.Unknown && operandType != VarType.Number)
                        Error($"Унарный минус применим только к number, получено {TypeName(operandType)}");
                    return VarType.Number;

                case TokenType.EXCL:
                    if (operandType != VarType.Unknown && operandType != VarType.Boolean)
                        Error($"Логическое отрицание применимо только к boolean, получено {TypeName(operandType)}");
                    return VarType.Boolean;

                default:
                    return VarType.Unknown;
            }
        }

        private VarType AnalyzeBinary(BinaryExpression expr)
        {
            VarType leftType = AnalyzeExpression(expr.Left);
            VarType rightType = AnalyzeExpression(expr.Right);

            switch (expr.Operator)
            {
                // Арифметические операции: только number → number
                case TokenType.MINUS:
                case TokenType.STAR:
                case TokenType.SLASH:
                    ExpectType(leftType, VarType.Number, $"левый операнд '{OperatorToString(expr.Operator)}'");
                    ExpectType(rightType, VarType.Number, $"правый операнд '{OperatorToString(expr.Operator)}'");
                    return VarType.Number;

                // Сложение: number + number → number ИЛИ string + string → string
                case TokenType.PLUS:
                    if (leftType == VarType.String && rightType == VarType.String)
                        return VarType.String;
                    if (leftType == VarType.Number && rightType == VarType.Number)
                        return VarType.Number;
                    if (leftType != VarType.Unknown && rightType != VarType.Unknown)
                    {
                        Error($"Оператор '+': оба операнда должны быть number или оба string, " +
                              $"получено {TypeName(leftType)} и {TypeName(rightType)}");
                    }
                    return VarType.Unknown;

                // Сравнения порядка: только number → boolean
                case TokenType.LT:
                case TokenType.GT:
                case TokenType.LTEQ:
                case TokenType.CTEQ:
                    ExpectType(leftType, VarType.Number, $"левый операнд '{OperatorToString(expr.Operator)}'");
                    ExpectType(rightType, VarType.Number, $"правый операнд '{OperatorToString(expr.Operator)}'");
                    return VarType.Boolean;

                // Равенство: оба одного типа → boolean
                case TokenType.EQEQ:
                case TokenType.NEQ:
                    if (leftType != VarType.Unknown && rightType != VarType.Unknown && leftType != rightType)
                    {
                        Error($"Оператор '{OperatorToString(expr.Operator)}': нельзя сравнивать " +
                              $"{TypeName(leftType)} и {TypeName(rightType)}");
                    }
                    return VarType.Boolean;

                // Логические операции: только boolean → boolean
                case TokenType.AND:
                case TokenType.OR:
                    ExpectType(leftType, VarType.Boolean, $"левый операнд '{OperatorToString(expr.Operator)}'");
                    ExpectType(rightType, VarType.Boolean, $"правый операнд '{OperatorToString(expr.Operator)}'");
                    return VarType.Boolean;

                default:
                    return VarType.Unknown;
            }
        }

        private void ExpectType(VarType actual, VarType expected, string context)
        {
            if (actual != VarType.Unknown && actual != expected)
            {
                Error($"{context}: ожидается {TypeName(expected)}, получено {TypeName(actual)}");
            }
        }

        private static string OperatorToString(TokenType op)
        {
            return op switch
            {
                TokenType.PLUS => "+",
                TokenType.MINUS => "-",
                TokenType.STAR => "*",
                TokenType.SLASH => "/",
                TokenType.LT => "<",
                TokenType.GT => ">",
                TokenType.LTEQ => "<=",
                TokenType.CTEQ => ">=",
                TokenType.EQEQ => "==",
                TokenType.NEQ => "!=",
                TokenType.AND => "&&",
                TokenType.OR => "||",
                _ => op.ToString()
            };
        }
    }
}
