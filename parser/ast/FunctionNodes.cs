using System.Collections.Generic;

namespace Lab1
{
    // Объявление функции: func add(a, b) { return a + b; }   (ЛР5)
    public class FunctionStatement : Statement
    {
        public string Name { get; }
        public List<string> Parameters { get; }
        public List<Statement> Body { get; }

        public FunctionStatement(string name, List<string> parameters, List<Statement> body)
        {
            Name = name;
            Parameters = parameters;
            Body = body;
        }
    }

    // Возврат значения из функции: return x + 1;  (или просто return;)
    public class ReturnStatement : Statement
    {
        public Expression? Value { get; }

        public ReturnStatement(Expression? value)
        {
            Value = value;
        }
    }

    // Выражение как инструкция: foo();   (например вызов функции ради побочного эффекта)
    public class ExpressionStatement : Statement
    {
        public Expression Expression { get; }

        public ExpressionStatement(Expression expression)
        {
            Expression = expression;
        }
    }

    // Вызов функции: add(1, 2)
    public class CallExpression : Expression
    {
        public string Callee { get; }
        public List<Expression> Arguments { get; }

        public CallExpression(string callee, List<Expression> arguments)
        {
            Callee = callee;
            Arguments = arguments;
        }
    }
}
