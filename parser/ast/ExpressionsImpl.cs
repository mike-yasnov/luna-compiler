namespace Lab1
{
    // Число: 42, 3.14
    public class NumberExpression : Expression
    {
        public double Value { get; }

        public NumberExpression(double value)
        {
            Value = value;
        }
    }

    // Булево значение: true, false
    public class BooleanExpression : Expression
    {
        public bool Value { get; }

        public BooleanExpression(bool value)
        {
            Value = value;
        }
    }

    // Строка: "hello"
    public class StringExpression : Expression
    {
        public string Value { get; }

        public StringExpression(string value)
        {
            Value = value;
        }
    }

    // Идентификатор (переменная): x, name
    public class IdentifierExpression : Expression
    {
        public string Name { get; }

        public IdentifierExpression(string name)
        {
            Name = name;
        }
    }

    // Бинарная операция: left + right, a == b
    public class BinaryExpression : Expression
    {
        public Expression Left { get; }
        public TokenType Operator { get; }
        public Expression Right { get; }

        public BinaryExpression(Expression left, TokenType op, Expression right)
        {
            Left = left;
            Operator = op;
            Right = right;
        }
    }

    // Унарная операция: !flag, -x
    public class UnaryExpression : Expression
    {
        public TokenType Operator { get; }
        public Expression Operand { get; }

        public UnaryExpression(TokenType op, Expression operand)
        {
            Operator = op;
            Operand = operand;
        }
    }
}
