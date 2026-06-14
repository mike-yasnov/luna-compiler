using System.Collections.Generic;

namespace Lab1
{
    // Литерал массива: [1, 2, 3]   (ЛР7)
    public class ArrayExpression : Expression
    {
        public List<Expression> Elements { get; }

        public ArrayExpression(List<Expression> elements)
        {
            Elements = elements;
        }
    }

    // Чтение элемента по индексу: arr[i]
    public class IndexExpression : Expression
    {
        public Expression Target { get; }
        public Expression Index { get; }

        public IndexExpression(Expression target, Expression index)
        {
            Target = target;
            Index = index;
        }
    }

    // Запись элемента по индексу: arr[i] = value;
    public class IndexAssignStatement : Statement
    {
        public Expression Target { get; }
        public Expression Index { get; }
        public Expression Value { get; }

        public IndexAssignStatement(Expression target, Expression index, Expression value)
        {
            Target = target;
            Index = index;
            Value = value;
        }
    }
}
