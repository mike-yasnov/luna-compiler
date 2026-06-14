namespace Lab1
{
    public enum TokenType {
        NUMBER,
        ID,
        STRING,
        TRUE, FALSE,
        VAR,

        PRINT,

        IF, ELSE,
        WHILE,

        // Функции (ЛР5)
        FUNC, RETURN,

        PLUS, MINUS, STAR, SLASH,
        EQ, EQEQ, EXCL, NEQ,
        LT, GT, LTEQ, CTEQ,
        AND, OR,

        LPAREN, RPAREN,
        LBRACE, RBRACE,
        LBRACKET, RBRACKET,   // Квадратные скобки для массивов (ЛР7)
        COMMA,                // Запятая (списки аргументов/элементов)
        SEMICOLON,

        EOF
    }
}