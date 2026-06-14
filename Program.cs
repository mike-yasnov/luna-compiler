using System;
using System.Collections.Generic;
using System.IO;

namespace Lab1
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // --- Режим CLI ---
            if (args.Length > 0)
            {
                if (args[0] == "--generate")
                {
                    int count = args.Length > 1 && int.TryParse(args[1], out int n) ? n : 12;
                    RunGenerated(count, seed: null);
                    return;
                }

                // Иначе — путь к файлу с программой на Luna
                if (File.Exists(args[0]))
                {
                    string code = File.ReadAllText(args[0]);
                    RunPipeline($"Файл: {args[0]}", code, showAst: true);
                    return;
                }

                Console.WriteLine($"Файл не найден: {args[0]}");
                return;
            }

            // --- Режим демонстрации всех лабораторных работ ---
            RunDemos();
        }

        // ============================================================
        // Конвейер компилятора: лексер → парсер → семантика → оптимизатор → интерпретатор
        // ============================================================
        static void RunPipeline(
            string title,
            string source,
            bool showAst = false,
            bool optimize = true,
            bool showOptimizedAst = false)
        {
            Console.WriteLine(new string('=', 64));
            Console.WriteLine($"  {title}");
            Console.WriteLine(new string('=', 64));
            Console.WriteLine("Исходный код:");
            Console.WriteLine(source.Trim());
            Console.WriteLine();

            try
            {
                // [1] Лексический анализ (ЛР1)
                Lexer lexer = new Lexer(source);
                List<Token> tokens = lexer.Tokenize();
                Console.WriteLine($"[1] Лексер: {tokens.Count} токенов");

                // [2] Синтаксический анализ (ЛР2)
                Parser parser = new Parser(tokens);
                List<Statement> ast = parser.Parse();
                Console.WriteLine($"[2] Парсер: AST построено ({ast.Count} инструкций верхнего уровня)");
                if (showAst)
                {
                    Console.WriteLine("--- AST ---");
                    new AstPrinter().Print(ast);
                }

                // [3] Семантический анализ (ЛР3)
                SemanticAnalyzer analyzer = new SemanticAnalyzer();
                List<SemanticError> errors = analyzer.Analyze(ast);
                if (errors.Count > 0)
                {
                    Console.WriteLine($"[3] Семантика: найдено ошибок — {errors.Count}");
                    foreach (SemanticError error in errors)
                    {
                        Console.WriteLine($"    [ОШИБКА] {error}");
                    }
                    Console.WriteLine("Выполнение прервано из-за семантических ошибок.");
                    Console.WriteLine();
                    return;
                }
                Console.WriteLine("[3] Семантика: ошибок не найдено");

                // [6] Оптимизация AST (ЛР6)
                List<Statement> toRun = ast;
                if (optimize)
                {
                    toRun = new Optimizer().Optimize(ast);
                    Console.WriteLine("[6] Оптимизатор: свёртка констант + устранение мёртвого кода применены");
                    if (showOptimizedAst)
                    {
                        Console.WriteLine("--- AST после оптимизации ---");
                        new AstPrinter().Print(toRun);
                    }
                }

                // [4/5/7] Интерпретация (ЛР4 — выполнение, ЛР5 — функции, ЛР7 — массивы)
                Console.WriteLine("[4] Интерпретатор — вывод программы:");
                Console.WriteLine(new string('-', 40));
                new Interpreter().Interpret(toRun);
                Console.WriteLine(new string('-', 40));
            }
            catch (RuntimeError ex)
            {
                Console.WriteLine($"[RUNTIME] Ошибка времени выполнения: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ОШИБКА] {ex.Message}");
            }

            Console.WriteLine();
        }

        // ============================================================
        // Демонстрации лабораторных работ 4-7
        // ============================================================
        static void RunDemos()
        {
            // ----- ЛР4: интерпретатор, циклы, ленивые && и || -----
            string demoBasic = @"
var count = 5;
var sum = 0;
var i = 1;
while (i <= count) {
    sum = sum + i;
    i = i + 1;
}
print ""Сумма чисел 1..5:"";
print sum;

var d = 0;
// Ленивое И: правый операнд (деление) не вычисляется, т.к. d == 0
if (d != 0 && 100 / d > 5) {
    print ""не должно напечататься"";
} else {
    print ""Ленивое && сработало: деления на ноль не произошло"";
}

var ready = true;
// Ленивое ИЛИ: правый операнд не вычисляется, т.к. слева true
if (ready || 100 / d > 5) {
    print ""Ленивое || сработало: правый операнд пропущен"";
}";
            RunPipeline("ЛР4 — Интерпретатор: циклы, print, ленивые && / ||", demoBasic);

            // ----- ЛР5: функции и рекурсия -----
            string demoFunctions = @"
func factorial(n) {
    if (n <= 1) {
        return 1;
    }
    return n * factorial(n - 1);
}

func fib(n) {
    if (n < 2) {
        return n;
    }
    return fib(n - 1) + fib(n - 2);
}

print ""factorial(5) ="";
print factorial(5);
print ""fib(10) ="";
print fib(10);";
            RunPipeline("ЛР5 — Функции и стек вызовов (рекурсия)", demoFunctions);

            // ----- ЛР7: массивы и пузырьковая сортировка -----
            string demoArrays = @"
var data = [5, 2, 8, 1, 9, 3];
var n = 6;
print ""Массив до сортировки:"";
print data;

var i = 0;
while (i < n) {
    var j = 0;
    while (j < n - 1 - i) {
        if (data[j] > data[j + 1]) {
            var temp = data[j];
            data[j] = data[j + 1];
            data[j + 1] = temp;
        }
        j = j + 1;
    }
    i = i + 1;
}

print ""Массив после сортировки:"";
print data;";
            RunPipeline("ЛР7 — Массивы и пузырьковая сортировка", demoArrays);

            // ----- ЛР6: оптимизация AST (показываем дерево до и после) -----
            string demoOptimize = @"
var area = 2 * 3 * 4;
var greeting = ""Hello, "" + ""World"";
var flag = 5 > 3 && 2 < 10;
print area;
print greeting;

if (false) {
    print ""это мёртвый код"";
}
if (1 + 1 == 2) {
    print ""эта ветка всегда выполняется"";
}
while (10 < 5) {
    print ""этот цикл никогда не выполнится"";
}";
            RunPipeline("ЛР6 — Оптимизатор AST (свёртка констант + мёртвый код)",
                demoOptimize, showAst: true, optimize: true, showOptimizedAst: true);

            // ----- ЛР3: демонстрация перехвата семантических ошибок -----
            string demoErrors = @"
var x = 10;
var name = ""hello"";
var bad = x + name;
if (x) { print 1; }
flag = 42;
var y = 1;
var y = 2;
foo(1, 2);";
            RunPipeline("ЛР3 — Семантический анализ: перехват ошибок типов", demoErrors);

            // ----- Генератор случайных программ (полный прогон) -----
            RunGenerated(14, seed: 42);
        }

        // Генерация случайной программы и её полный прогон через конвейер
        static void RunGenerated(int statementCount, int? seed)
        {
            RandomProgramGenerator generator = new RandomProgramGenerator(seed);
            string program = generator.Generate(statementCount);
            string title = seed.HasValue
                ? $"Генератор случайных программ (seed={seed})"
                : "Генератор случайных программ";
            RunPipeline(title, program);
        }
    }
}
