using System;
using System.Collections.Generic;

namespace Lab1
{
    public class AstPrinter
    {
        private int indent = 0;

        public void Print(List<Statement> statements)
        {
            foreach (Statement stmt in statements)
            {
                PrintStatement(stmt);
            }
        }

        private void PrintLine(string text)
        {
            Console.WriteLine(new string(' ', indent * 2) + text);
        }

        // ==================== Инструкции ====================

        private void PrintStatement(Statement stmt)
        {
            switch (stmt)
            {
                case VarStatement s:
                    PrintLine($"VarDeclaration: {s.Name}");
                    if (s.Initializer != null)
                    {
                        indent++;
                        PrintLine("Initializer:");
                        indent++;
                        PrintExpression(s.Initializer);
                        indent -= 2;
                    }
                    break;

                case AssignStatement s:
                    PrintLine($"Assign: {s.Name}");
                    indent++;
                    PrintExpression(s.Value);
                    indent--;
                    break;

                case PrintStatement s:
                    PrintLine("Print:");
                    indent++;
                    PrintExpression(s.Expression);
                    indent--;
                    break;

                case IfStatement s:
                    PrintLine("If:");
                    indent++;
                    PrintLine("Condition:");
                    indent++;
                    PrintExpression(s.Condition);
                    indent--;
                    PrintLine("Then:");
                    indent++;
                    PrintStatement(s.ThenBranch);
                    indent--;
                    if (s.ElseBranch != null)
                    {
                        PrintLine("Else:");
                        indent++;
                        PrintStatement(s.ElseBranch);
                        indent--;
                    }
                    indent--;
                    break;

                case WhileStatement s:
                    PrintLine("While:");
                    indent++;
                    PrintLine("Condition:");
                    indent++;
                    PrintExpression(s.Condition);
                    indent--;
                    PrintLine("Body:");
                    indent++;
                    PrintStatement(s.Body);
                    indent--;
                    indent--;
                    break;

                case BlockStatement s:
                    PrintLine("Block:");
                    indent++;
                    foreach (Statement inner in s.Statements)
                    {
                        PrintStatement(inner);
                    }
                    indent--;
                    break;

                case FunctionStatement s:
                    PrintLine($"Function: {s.Name}({string.Join(", ", s.Parameters)})");
                    indent++;
                    PrintLine("Body:");
                    indent++;
                    foreach (Statement inner in s.Body)
                    {
                        PrintStatement(inner);
                    }
                    indent -= 2;
                    break;

                case ReturnStatement s:
                    PrintLine("Return:");
                    if (s.Value != null)
                    {
                        indent++;
                        PrintExpression(s.Value);
                        indent--;
                    }
                    break;

                case ExpressionStatement s:
                    PrintLine("ExpressionStatement:");
                    indent++;
                    PrintExpression(s.Expression);
                    indent--;
                    break;

                case IndexAssignStatement s:
                    PrintLine("IndexAssign:");
                    indent++;
                    PrintLine("Target:");
                    indent++;
                    PrintExpression(s.Target);
                    indent--;
                    PrintLine("Index:");
                    indent++;
                    PrintExpression(s.Index);
                    indent--;
                    PrintLine("Value:");
                    indent++;
                    PrintExpression(s.Value);
                    indent--;
                    indent--;
                    break;
            }
        }

        // ==================== Выражения ====================

        private void PrintExpression(Expression expr)
        {
            switch (expr)
            {
                case NumberExpression e:
                    PrintLine($"Number: {e.Value}");
                    break;

                case BooleanExpression e:
                    PrintLine($"Boolean: {e.Value}");
                    break;

                case StringExpression e:
                    PrintLine($"String: \"{e.Value}\"");
                    break;

                case IdentifierExpression e:
                    PrintLine($"Identifier: {e.Name}");
                    break;

                case BinaryExpression e:
                    PrintLine($"Binary: {e.Operator}");
                    indent++;
                    PrintLine("Left:");
                    indent++;
                    PrintExpression(e.Left);
                    indent--;
                    PrintLine("Right:");
                    indent++;
                    PrintExpression(e.Right);
                    indent--;
                    indent--;
                    break;

                case UnaryExpression e:
                    PrintLine($"Unary: {e.Operator}");
                    indent++;
                    PrintExpression(e.Operand);
                    indent--;
                    break;

                case CallExpression e:
                    PrintLine($"Call: {e.Callee}");
                    indent++;
                    PrintLine($"Arguments ({e.Arguments.Count}):");
                    indent++;
                    foreach (Expression arg in e.Arguments)
                    {
                        PrintExpression(arg);
                    }
                    indent -= 2;
                    break;

                case ArrayExpression e:
                    PrintLine($"Array ({e.Elements.Count}):");
                    indent++;
                    foreach (Expression el in e.Elements)
                    {
                        PrintExpression(el);
                    }
                    indent--;
                    break;

                case IndexExpression e:
                    PrintLine("Index:");
                    indent++;
                    PrintLine("Target:");
                    indent++;
                    PrintExpression(e.Target);
                    indent--;
                    PrintLine("Index:");
                    indent++;
                    PrintExpression(e.Index);
                    indent--;
                    indent--;
                    break;
            }
        }
    }
}
