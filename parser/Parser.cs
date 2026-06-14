using System;
using System.Collections.Generic;

namespace Lab1
{
    public class Parser
    {
        private readonly List<Token> tokens;
        private int position;

        public Parser(List<Token> tokens)
        {
            this.tokens = tokens;
            this.position = 0;
        }


        // Текущий токен
        private Token Peek()
        {
            return tokens[position];
        }

        // Предыдущий токен
        private Token Previous()
        {
            return tokens[position - 1];
        }

        // Достигли конца?
        private bool IsAtEnd()
        {
            return Peek().Type == TokenType.EOF;
        }

        // Сдвинуть позицию и вернуть предыдущий токен
        private Token Advance()
        {
            if (!IsAtEnd())
            {
                position++;
            }
            return Previous();
        }

        // Если текущий токен совпадает, съедаем его
        private bool Match(params TokenType[] types)
        {
            foreach (TokenType type in types)
            {
                if (Peek().Type == type)
                {
                    Advance();
                    return true;
                }
            }
            return false;
        }

        // Жёстко требуем токен, иначе — ошибка
        private Token Consume(TokenType type, string errorMsg)
        {
            if (Peek().Type == type)
            {
                return Advance();
            }
            throw new Exception($"[Позиция {Peek().Position}] {errorMsg}, но встречено '{Peek().Value}'");
        }

        // Парсинг программы — список инструкций
        public List<Statement> Parse()
        {
            List<Statement> statements = new List<Statement>();

            while (!IsAtEnd())
            {
                statements.Add(ParseStatement());
            }

            return statements;
        }


        private Statement ParseStatement()
        {
            if (Match(TokenType.VAR))
                return ParseVarDeclaration();

            if (Match(TokenType.PRINT))
                return ParsePrintStatement();

            if (Match(TokenType.IF))
                return ParseIfStatement();

            if (Match(TokenType.WHILE))
                return ParseWhileStatement();

            if (Match(TokenType.FUNC))
                return ParseFunctionDeclaration();

            if (Match(TokenType.RETURN))
                return ParseReturnStatement();

            if (Match(TokenType.LBRACE))
                return ParseBlock();

            return ParseExpressionOrAssignment();
        }

        // func <ИМЯ> ( <ПАРАМЕТРЫ> ) { <ТЕЛО> }     (ЛР5)
        private Statement ParseFunctionDeclaration()
        {
            Token nameToken = Consume(TokenType.ID, "Ожидается имя функции после 'func'");
            Consume(TokenType.LPAREN, "Ожидается '(' после имени функции");

            List<string> parameters = new List<string>();
            if (Peek().Type != TokenType.RPAREN)
            {
                do
                {
                    Token param = Consume(TokenType.ID, "Ожидается имя параметра");
                    parameters.Add(param.Value);
                } while (Match(TokenType.COMMA));
            }

            Consume(TokenType.RPAREN, "Ожидается ')' после списка параметров");
            Consume(TokenType.LBRACE, "Ожидается '{' перед телом функции");

            List<Statement> body = new List<Statement>();
            while (!IsAtEnd() && Peek().Type != TokenType.RBRACE)
            {
                body.Add(ParseStatement());
            }
            Consume(TokenType.RBRACE, "Ожидается '}' в конце тела функции");

            return new FunctionStatement(nameToken.Value, parameters, body);
        }

        // return [<ВЫРАЖЕНИЕ>] ;
        private Statement ParseReturnStatement()
        {
            Expression? value = null;
            if (Peek().Type != TokenType.SEMICOLON)
            {
                value = ParseExpression();
            }
            Consume(TokenType.SEMICOLON, "Ожидается ';' после 'return'");
            return new ReturnStatement(value);
        }

        // var <ИМЯ> = <ВЫРАЖЕНИЕ> ;
        private Statement ParseVarDeclaration()
        {
            Token nameToken = Consume(TokenType.ID, "Ожидается имя переменной после 'var'");

            Expression? initializer = null;

            if (Match(TokenType.EQ))
            {
                initializer = ParseExpression();
            }

            Consume(TokenType.SEMICOLON, "Ожидается ';' после объявления переменной");
            return new VarStatement(nameToken.Value, initializer);
        }

        // print
        private Statement ParsePrintStatement()
        {
            Expression expr = ParseExpression();
            Consume(TokenType.SEMICOLON, "Ожидается ';' после print");
            return new PrintStatement(expr);
        }

        // if 
        private Statement ParseIfStatement()
        {
            Consume(TokenType.LPAREN, "Ожидается '(' после 'if'");
            Expression condition = ParseExpression();
            Consume(TokenType.RPAREN, "Ожидается ')' после условия if");

            Statement thenBranch = ParseStatement();

            Statement? elseBranch = null;
            if (Match(TokenType.ELSE))
            {
                elseBranch = ParseStatement();
            }

            return new IfStatement(condition, thenBranch, elseBranch);
        }

        // while 
        private Statement ParseWhileStatement()
        {
            Consume(TokenType.LPAREN, "Ожидается '(' после 'while'");
            Expression condition = ParseExpression();
            Consume(TokenType.RPAREN, "Ожидается ')' после условия while");

            Statement body = ParseStatement();

            return new WhileStatement(condition, body);
        }

        // { <ИНСТРУКЦИЯ>* }
        private Statement ParseBlock()
        {
            List<Statement> statements = new List<Statement>();

            while (!IsAtEnd() && Peek().Type != TokenType.RBRACE)
            {
                statements.Add(ParseStatement());
            }

            Consume(TokenType.RBRACE, "Ожидается '}' в конце блока");
            return new BlockStatement(statements);
        }

        // Присваивание или выражение-инструкция
        private Statement ParseExpressionOrAssignment()
        {
            // Сначала разбираем левую часть как выражение.
            // Оператор '=' не входит в грамматику выражений, поэтому он остаётся
            // следующим токеном и однозначно сигнализирует о присваивании.
            Expression target = ParseExpression();

            if (Match(TokenType.EQ))
            {
                Expression value = ParseExpression();
                Consume(TokenType.SEMICOLON, "Ожидается ';' после присваивания");

                if (target is IdentifierExpression id)
                {
                    return new AssignStatement(id.Name, value);
                }
                if (target is IndexExpression ix)
                {
                    return new IndexAssignStatement(ix.Target, ix.Index, value);
                }

                throw new Exception($"[Позиция {Previous().Position}] Недопустимая цель присваивания");
            }

            // Иначе — выражение как инструкция (например вызов функции)
            Consume(TokenType.SEMICOLON, "Ожидается ';'");
            return new ExpressionStatement(target);
        }

        // ==================== Парсинг выражений (Expressions) ====================
        // Цепочка по приоритету: Or → And → Equality → Comparison → Addition → Multiplication → Unary → Primary

        private Expression ParseExpression()
        {
            return ParseOr();
        }

        // ||
        private Expression ParseOr()
        {
            Expression expr = ParseAnd();

            while (Match(TokenType.OR))
            {
                TokenType op = Previous().Type;
                Expression right = ParseAnd();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // &&
        private Expression ParseAnd()
        {
            Expression expr = ParseEquality();

            while (Match(TokenType.AND))
            {
                TokenType op = Previous().Type;
                Expression right = ParseEquality();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // == !=
        private Expression ParseEquality()
        {
            Expression expr = ParseComparison();

            while (Match(TokenType.EQEQ, TokenType.NEQ))
            {
                TokenType op = Previous().Type;
                Expression right = ParseComparison();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // < > <= >=
        private Expression ParseComparison()
        {
            Expression expr = ParseAddition();

            while (Match(TokenType.LT, TokenType.GT, TokenType.LTEQ, TokenType.CTEQ))
            {
                TokenType op = Previous().Type;
                Expression right = ParseAddition();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // + -
        private Expression ParseAddition()
        {
            Expression expr = ParseMultiplication();

            while (Match(TokenType.PLUS, TokenType.MINUS))
            {
                TokenType op = Previous().Type;
                Expression right = ParseMultiplication();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // * /
        private Expression ParseMultiplication()
        {
            Expression expr = ParseUnary();

            while (Match(TokenType.STAR, TokenType.SLASH))
            {
                TokenType op = Previous().Type;
                Expression right = ParseUnary();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        // !
        private Expression ParseUnary()
        {
            if (Match(TokenType.EXCL, TokenType.MINUS))
            {
                TokenType op = Previous().Type;
                Expression operand = ParseUnary();
                return new UnaryExpression(op, operand);
            }

            return ParsePostfix();
        }

        // Постфиксные операции: индексация массива arr[i], в т.ч. цепочки arr[i][j]  (ЛР7)
        private Expression ParsePostfix()
        {
            Expression expr = ParsePrimary();

            while (Match(TokenType.LBRACKET))
            {
                Expression index = ParseExpression();
                Consume(TokenType.RBRACKET, "Ожидается ']' после индекса");
                expr = new IndexExpression(expr, index);
            }

            return expr;
        }

        // Примитивы
        private Expression ParsePrimary()
        {
            // Число
            if (Match(TokenType.NUMBER))
            {
                return new NumberExpression(double.Parse(Previous().Value, System.Globalization.CultureInfo.InvariantCulture));
            }

            // Булево значение
            if (Match(TokenType.TRUE))
            {
                return new BooleanExpression(true);
            }
            if (Match(TokenType.FALSE))
            {
                return new BooleanExpression(false);
            }

            // Строка
            if (Match(TokenType.STRING))
            {
                return new StringExpression(Previous().Value);
            }

            // Идентификатор или вызов функции
            if (Match(TokenType.ID))
            {
                string name = Previous().Value;

                // Вызов функции: ИМЯ ( аргументы )   (ЛР5)
                if (Match(TokenType.LPAREN))
                {
                    List<Expression> arguments = new List<Expression>();
                    if (Peek().Type != TokenType.RPAREN)
                    {
                        do
                        {
                            arguments.Add(ParseExpression());
                        } while (Match(TokenType.COMMA));
                    }
                    Consume(TokenType.RPAREN, "Ожидается ')' после аргументов");
                    return new CallExpression(name, arguments);
                }

                return new IdentifierExpression(name);
            }

            // Литерал массива: [ e1, e2, ... ]   (ЛР7)
            if (Match(TokenType.LBRACKET))
            {
                List<Expression> elements = new List<Expression>();
                if (Peek().Type != TokenType.RBRACKET)
                {
                    do
                    {
                        elements.Add(ParseExpression());
                    } while (Match(TokenType.COMMA));
                }
                Consume(TokenType.RBRACKET, "Ожидается ']' в конце литерала массива");
                return new ArrayExpression(elements);
            }

            // Скобки
            if (Match(TokenType.LPAREN))
            {
                Expression expr = ParseExpression();
                Consume(TokenType.RPAREN, "Ожидается ')' после выражения");
                return expr;
            }

            throw new Exception($"[Позиция {Peek().Position}] Неожиданный токен '{Peek().Value}'");
        }
    }
}
