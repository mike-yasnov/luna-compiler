using System.Collections.Generic;

namespace Lab1
{
    // Объявление переменной: var x = 10;
    public class VarStatement : Statement
    {
        public string Name { get; }
        public Expression? Initializer { get; }

        public VarStatement(string name, Expression? initializer)
        {
            Name = name;
            Initializer = initializer;
        }
    }

    // Присваивание: x = 10;
    public class AssignStatement : Statement
    {
        public string Name { get; }
        public Expression Value { get; }

        public AssignStatement(string name, Expression value)
        {
            Name = name;
            Value = value;
        }
    }

    // Вывод: print x + 2;
    public class PrintStatement : Statement
    {
        public Expression Expression { get; }

        public PrintStatement(Expression expression)
        {
            Expression = expression;
        }
    }

    // Условие: if (x > 5) { ... } else { ... }
    public class IfStatement : Statement
    {
        public Expression Condition { get; }
        public Statement ThenBranch { get; }
        public Statement? ElseBranch { get; }

        public IfStatement(Expression condition, Statement thenBranch, Statement? elseBranch)
        {
            Condition = condition;
            ThenBranch = thenBranch;
            ElseBranch = elseBranch;
        }
    }

    // Цикл: while (x > 0) { ... }
    public class WhileStatement : Statement
    {
        public Expression Condition { get; }
        public Statement Body { get; }

        public WhileStatement(Expression condition, Statement body)
        {
            Condition = condition;
            Body = body;
        }
    }

    // Блок: { stmt1; stmt2; }
    public class BlockStatement : Statement
    {
        public List<Statement> Statements { get; }

        public BlockStatement(List<Statement> statements)
        {
            Statements = statements;
        }
    }
}
