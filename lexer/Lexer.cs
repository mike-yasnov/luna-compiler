using System.Text;
using System.Collections.Generic;

namespace Lab1
{
    public class Lexer
    {
        private readonly string input;
        private readonly int length;
        private int position;
        private char currentChar;

        public Lexer(string input)
        {
            this.input = input;
            this.length = input.Length;
            this.position = 0;
            this.currentChar = length > 0 ? input[0] : '\0';
        }

        // Продвижение на следующий символ
        private void Advance()
        {
            position++;
            if (position < length)
            {
                currentChar = input[position];
            }
            else
            {
                currentChar = '\0';
            }
        }

        // Заглянуть вперёд на один символ
        private char Peek(int offset = 1)
        {
            int peekPos = position + offset;
            if (peekPos < length)
            {
                return input[peekPos];
            }
            return '\0';
        }

        // Пропуск пробельных символов
        private void SkipWhitespace()
        {
            while (currentChar != '\0' && char.IsWhiteSpace(currentChar))
            {
                Advance();
            }
        }

        // Пропуск комментариев
        private void SkipComment()
        {
            if (currentChar == '/' && Peek() == '/')
            {
                // Однострочный комментарий
                while (currentChar != '\0' && currentChar != '\n')
                {
                    Advance();
                }
            }
        }

        // Разбор числа
        private Token ReadNumber()
        {
            int startPos = position;
            StringBuilder sb = new StringBuilder();

            while (currentChar != '\0' && char.IsDigit(currentChar))
            {
                sb.Append(currentChar);
                Advance();
            }

            // Поддержка вещественных чисел
            if (currentChar == '.' && char.IsDigit(Peek()))
            {
                sb.Append(currentChar);
                Advance();

                while (currentChar != '\0' && char.IsDigit(currentChar))
                {
                    sb.Append(currentChar);
                    Advance();
                }
            }

            return new Token(TokenType.NUMBER, sb.ToString(), startPos);
        }

        // Разбор строки
        private Token ReadString()
        {
            int startPos = position;
            StringBuilder sb = new StringBuilder();

            Advance(); // Пропускаем открывающую кавычку

            while (currentChar != '\0' && currentChar != '"')
            {
                if (currentChar == '\\' && Peek() == '"')
                {
                    // Обработка экранированных кавычек
                    Advance();
                    sb.Append(currentChar);
                    Advance();
                }
                else
                {
                    sb.Append(currentChar);
                    Advance();
                }
            }

            if (currentChar == '"')
            {
                Advance(); // Пропускаем закрывающую кавычку
            }
            else
            {
                throw new System.Exception($"Незакрытая строка на позиции {startPos}");
            }

            return new Token(TokenType.STRING, sb.ToString(), startPos);
        }

        // Разбор идентификатора или ключевого слова
        private Token ReadIdentifier()
        {
            int startPos = position;
            StringBuilder sb = new StringBuilder();

            while (currentChar != '\0' && (char.IsLetterOrDigit(currentChar) || currentChar == '_'))
            {
                sb.Append(currentChar);
                Advance();
            }

            string value = sb.ToString();
            TokenType type = GetKeywordType(value);

            return new Token(type, value, startPos);
        }

        // Определение типа ключевого слова
        private TokenType GetKeywordType(string word)
        {
            switch (word)
            {
                case "var":
                    return TokenType.VAR;
                case "print":
                    return TokenType.PRINT;
                case "if":
                    return TokenType.IF;
                case "else":
                    return TokenType.ELSE;
                case "while":
                    return TokenType.WHILE;
                case "func":
                    return TokenType.FUNC;
                case "return":
                    return TokenType.RETURN;
                case "true":
                    return TokenType.TRUE;
                case "false":
                    return TokenType.FALSE;
                default:
                    return TokenType.ID;
            }
        }

        // Получение следующего токена
        public Token Next()
        {
            while (currentChar != '\0')
            {
                // Пропуск пробелов
                if (char.IsWhiteSpace(currentChar))
                {
                    SkipWhitespace();
                    continue;
                }

                // Пропуск комментариев
                if (currentChar == '/' && Peek() == '/')
                {
                    SkipComment();
                    continue;
                }

                // Числа
                if (char.IsDigit(currentChar))
                {
                    return ReadNumber();
                }

                // Строки
                if (currentChar == '"')
                {
                    return ReadString();
                }

                // Идентификаторы и ключевые слова
                if (char.IsLetter(currentChar) || currentChar == '_')
                {
                    return ReadIdentifier();
                }

                // Операторы и разделители
                int pos = position;
                char ch = currentChar;

                switch (ch)
                {
                    case '+':
                        Advance();
                        return new Token(TokenType.PLUS, "+", pos);
                    case '-':
                        Advance();
                        return new Token(TokenType.MINUS, "-", pos);
                    case '*':
                        Advance();
                        return new Token(TokenType.STAR, "*", pos);
                    case '/':
                        Advance();
                        return new Token(TokenType.SLASH, "/", pos);
                    case '(':
                        Advance();
                        return new Token(TokenType.LPAREN, "(", pos);
                    case ')':
                        Advance();
                        return new Token(TokenType.RPAREN, ")", pos);
                    case '{':
                        Advance();
                        return new Token(TokenType.LBRACE, "{", pos);
                    case '}':
                        Advance();
                        return new Token(TokenType.RBRACE, "}", pos);
                    case '[':
                        Advance();
                        return new Token(TokenType.LBRACKET, "[", pos);
                    case ']':
                        Advance();
                        return new Token(TokenType.RBRACKET, "]", pos);
                    case ',':
                        Advance();
                        return new Token(TokenType.COMMA, ",", pos);
                    case ';':
                        Advance();
                        return new Token(TokenType.SEMICOLON, ";", pos);

                    case '=':
                        Advance();
                        if (currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.EQEQ, "==", pos);
                        }
                        return new Token(TokenType.EQ, "=", pos);

                    case '!':
                        Advance();
                        if (currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.NEQ, "!=", pos);
                        }
                        return new Token(TokenType.EXCL, "!", pos);

                    case '<':
                        Advance();
                        if (currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.LTEQ, "<=", pos);
                        }
                        return new Token(TokenType.LT, "<", pos);

                    case '>':
                        Advance();
                        if (currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.CTEQ, ">=", pos);
                        }
                        return new Token(TokenType.GT, ">", pos);

                    case '&':
                        Advance();
                        if (currentChar == '&')
                        {
                            Advance();
                            return new Token(TokenType.AND, "&&", pos);
                        }
                        throw new System.Exception($"Неожиданный символ '&' на позиции {pos}");

                    case '|':
                        Advance();
                        if (currentChar == '|')
                        {
                            Advance();
                            return new Token(TokenType.OR, "||", pos);
                        }
                        throw new System.Exception($"Неожиданный символ '|' на позиции {pos}");

                    default:
                        throw new System.Exception($"Неизвестный символ '{ch}' на позиции {pos}");
                }
            }

            return new Token(TokenType.EOF, "", position);
        }

        // Токенизация всего входа
        public List<Token> Tokenize()
        {
            List<Token> tokens = new List<Token>();
            Token token;

            do
            {
                token = Next();
                tokens.Add(token);
            } while (token.Type != TokenType.EOF);

            return tokens;
        }
    }
}