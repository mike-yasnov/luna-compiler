using System;
using System.Collections.Generic;

namespace Lab1
{
    // Оптимизатор AST (Middle-end, Tree Rewriter) — ЛР6.
    // Преобразует дерево до выполнения:
    //   * Свёртка констант (Constant Folding) — вычисление статических выражений;
    //   * Устранение мёртвого кода (Dead Code Elimination) — удаление недостижимых веток.
    // Все методы возвращают НОВЫЕ узлы (исходное дерево не мутируется).
    public class Optimizer
    {
        public List<Statement> Optimize(List<Statement> statements)
        {
            return OptimizeStatementList(statements);
        }

        private List<Statement> OptimizeStatementList(List<Statement> statements)
        {
            List<Statement> result = new List<Statement>();
            foreach (Statement stmt in statements)
            {
                Statement? optimized = OptimizeStatement(stmt);
                if (optimized != null)
                {
                    result.Add(optimized);
                }

                // Устранение недостижимого кода: всё после return в этом блоке отбрасываем.
                if (stmt is ReturnStatement)
                {
                    break;
                }
            }
            return result;
        }

        // ==================== Инструкции ====================
        // Возврат null означает, что инструкция оказалась мёртвым кодом и удалена.

        private Statement? OptimizeStatement(Statement stmt)
        {
            switch (stmt)
            {
                case VarStatement s:
                    return new VarStatement(s.Name,
                        s.Initializer != null ? OptimizeExpression(s.Initializer) : null);

                case AssignStatement s:
                    return new AssignStatement(s.Name, OptimizeExpression(s.Value));

                case PrintStatement s:
                    return new PrintStatement(OptimizeExpression(s.Expression));

                case ExpressionStatement s:
                    return new ExpressionStatement(OptimizeExpression(s.Expression));

                case ReturnStatement s:
                    return new ReturnStatement(
                        s.Value != null ? OptimizeExpression(s.Value) : null);

                case IndexAssignStatement s:
                    return new IndexAssignStatement(
                        OptimizeExpression(s.Target),
                        OptimizeExpression(s.Index),
                        OptimizeExpression(s.Value));

                case BlockStatement s:
                    return new BlockStatement(OptimizeStatementList(s.Statements));

                case FunctionStatement s:
                    return new FunctionStatement(s.Name, s.Parameters,
                        OptimizeStatementList(s.Body));

                case IfStatement s:
                    return OptimizeIf(s);

                case WhileStatement s:
                    return OptimizeWhile(s);

                default:
                    return stmt;
            }
        }

        private Statement? OptimizeIf(IfStatement stmt)
        {
            Expression cond = OptimizeExpression(stmt.Condition);

            // Dead Code Elimination: если условие свернулось в константу — оставляем
            // только живую ветку, мёртвую отбрасываем.
            if (cond is BooleanExpression b)
            {
                if (b.Value)
                {
                    return OptimizeStatement(stmt.ThenBranch);
                }
                return stmt.ElseBranch != null ? OptimizeStatement(stmt.ElseBranch) : null;
            }

            Statement? thenBranch = OptimizeStatement(stmt.ThenBranch) ?? new BlockStatement(new List<Statement>());
            Statement? elseBranch = stmt.ElseBranch != null ? OptimizeStatement(stmt.ElseBranch) : null;
            return new IfStatement(cond, thenBranch, elseBranch);
        }

        private Statement? OptimizeWhile(WhileStatement stmt)
        {
            Expression cond = OptimizeExpression(stmt.Condition);

            // while(false) — тело никогда не выполнится, удаляем цикл целиком.
            if (cond is BooleanExpression b && !b.Value)
            {
                return null;
            }

            Statement body = OptimizeStatement(stmt.Body) ?? new BlockStatement(new List<Statement>());
            return new WhileStatement(cond, body);
        }

        // ==================== Выражения ====================

        private Expression OptimizeExpression(Expression expr)
        {
            switch (expr)
            {
                case UnaryExpression e:
                    return OptimizeUnary(e);

                case BinaryExpression e:
                    return OptimizeBinary(e);

                case CallExpression e:
                    List<Expression> args = new List<Expression>();
                    foreach (Expression arg in e.Arguments)
                    {
                        args.Add(OptimizeExpression(arg));
                    }
                    return new CallExpression(e.Callee, args);

                case ArrayExpression e:
                    List<Expression> elements = new List<Expression>();
                    foreach (Expression el in e.Elements)
                    {
                        elements.Add(OptimizeExpression(el));
                    }
                    return new ArrayExpression(elements);

                case IndexExpression e:
                    return new IndexExpression(
                        OptimizeExpression(e.Target),
                        OptimizeExpression(e.Index));

                default:
                    // Литералы и идентификаторы не упрощаются
                    return expr;
            }
        }

        private Expression OptimizeUnary(UnaryExpression expr)
        {
            Expression operand = OptimizeExpression(expr.Operand);

            // Свёртка: -<число> и !<булево>
            if (expr.Operator == TokenType.MINUS && operand is NumberExpression n)
            {
                return new NumberExpression(-n.Value);
            }
            if (expr.Operator == TokenType.EXCL && operand is BooleanExpression b)
            {
                return new BooleanExpression(!b.Value);
            }

            return new UnaryExpression(expr.Operator, operand);
        }

        private Expression OptimizeBinary(BinaryExpression expr)
        {
            Expression left = OptimizeExpression(expr.Left);
            Expression right = OptimizeExpression(expr.Right);

            // Короткое замыкание по константному ЛЕВОМУ операнду (безопасно: левый
            // операнд-константа не имеет побочных эффектов и вычисляется первым).
            if (expr.Operator == TokenType.AND && left is BooleanExpression la)
            {
                return la.Value ? right : new BooleanExpression(false);
            }
            if (expr.Operator == TokenType.OR && left is BooleanExpression lo)
            {
                return lo.Value ? new BooleanExpression(true) : right;
            }

            // Полная свёртка: оба операнда — литералы
            Expression? folded = TryFold(expr.Operator, left, right);
            if (folded != null)
            {
                return folded;
            }

            return new BinaryExpression(left, expr.Operator, right);
        }

        // Пытается вычислить бинарную операцию над двумя литералами. null — свернуть нельзя.
        private static Expression? TryFold(TokenType op, Expression left, Expression right)
        {
            // Числовые операции
            if (left is NumberExpression ln && right is NumberExpression rn)
            {
                double a = ln.Value, b = rn.Value;
                switch (op)
                {
                    case TokenType.PLUS: return new NumberExpression(a + b);
                    case TokenType.MINUS: return new NumberExpression(a - b);
                    case TokenType.STAR: return new NumberExpression(a * b);
                    case TokenType.SLASH:
                        // Гард: деление на ноль не сворачиваем — пусть сработает в рантайме
                        if (b == 0) return null;
                        return new NumberExpression(a / b);
                    case TokenType.LT: return new BooleanExpression(a < b);
                    case TokenType.GT: return new BooleanExpression(a > b);
                    case TokenType.LTEQ: return new BooleanExpression(a <= b);
                    case TokenType.CTEQ: return new BooleanExpression(a >= b);
                    case TokenType.EQEQ: return new BooleanExpression(a == b);
                    case TokenType.NEQ: return new BooleanExpression(a != b);
                }
            }

            // Конкатенация строковых литералов
            if (left is StringExpression ls && right is StringExpression rs)
            {
                switch (op)
                {
                    case TokenType.PLUS: return new StringExpression(ls.Value + rs.Value);
                    case TokenType.EQEQ: return new BooleanExpression(ls.Value == rs.Value);
                    case TokenType.NEQ: return new BooleanExpression(ls.Value != rs.Value);
                }
            }

            // Логические операции над булевыми литералами (когда оба константны)
            if (left is BooleanExpression lb && right is BooleanExpression rb)
            {
                switch (op)
                {
                    case TokenType.AND: return new BooleanExpression(lb.Value && rb.Value);
                    case TokenType.OR: return new BooleanExpression(lb.Value || rb.Value);
                    case TokenType.EQEQ: return new BooleanExpression(lb.Value == rb.Value);
                    case TokenType.NEQ: return new BooleanExpression(lb.Value != rb.Value);
                }
            }

            return null;
        }
    }
}
