using System;
using System.Collections.Generic;
using System.Text;

namespace Lab1
{
    // Генератор случайных программ на языке Luna.
    // Адаптация и расширение оригинала:
    //   https://github.com/i-p-loginov/CompilerLabs/blob/master/CompilerLabs.Core/RandomProgramGenerator.cs
    //
    // Отличия от оригинала:
    //   * namespace Lab1, грамматика Luna;
    //   * корректные области видимости (стек scope'ов) — переменные из вложенных блоков
    //     не «утекают» наружу, поэтому программы проходят семантический анализ;
    //   * имена переменных уникальны глобально — нет переобъявления;
    //   * расширение: генерация функций (func ... return ...) и их вызовов (ЛР5),
    //     массивов (литералы, чтение и запись по индексу) (ЛР7).
    //
    // Генерируется типобезопасный код: арифметика — над числами, условия — boolean;
    // вызовы функций и индексация дают «неизвестный» тип, который семантика пропускает.
    public class RandomProgramGenerator
    {
        private readonly Random _random;

        // Дружелюбные основы для имён (к ним при нехватке добавляется числовой суффикс)
        private readonly string[] _varBaseNames = { "x", "y", "z", "alpha", "beta", "count", "total", "index", "sum", "acc", "value" };
        private readonly string[] _funcBaseNames = { "add", "mul", "calc", "step", "apply", "mix" };

        private readonly string[] _mathOps = { "+", "-", "*" };           // '/' добавляется отдельно с ненулевым делителем
        private readonly string[] _compareOps = { "==", "!=", "<", ">", "<=", ">=" };
        private readonly string[] _logicOps = { "&&", "||" };

        // Стек областей видимости — список имён переменных в каждой области
        private readonly List<List<string>> _scopes = new();
        // Все когда-либо использованные имена (для глобальной уникальности)
        private readonly HashSet<string> _usedNames = new();
        // Переменные-массивы: имя → длина (имена уникальны, поэтому staleness не возникает)
        private readonly Dictionary<string, int> _arrayLengths = new();
        // Объявленные функции: имя → арность
        private readonly Dictionary<string, int> _functions = new();
        private int _nameCounter;

        public RandomProgramGenerator(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        /// <summary>Генерирует случайную программу.</summary>
        /// <param name="statementCount">Количество инструкций на верхнем уровне.</param>
        public string Generate(int statementCount = 12)
        {
            _scopes.Clear();
            _usedNames.Clear();
            _arrayLengths.Clear();
            _functions.Clear();
            _nameCounter = 0;

            var builder = new StringBuilder();
            EnterScope(); // глобальная область

            // 1-2 функции в начале программы (ЛР5)
            int funcCount = _random.Next(1, 3);
            for (int i = 0; i < funcCount; i++)
            {
                GenerateFunction(builder);
                builder.AppendLine();
            }

            // Пара переменных в самом начале — чтобы было с чем работать
            for (int i = 0; i < 3; i++)
            {
                builder.AppendLine(GenerateVarDeclaration(0));
            }

            // Один массив (ЛР7)
            builder.AppendLine(GenerateArrayDeclaration(0));

            // Основное тело
            GenerateBlock(builder, statementCount, 0);

            ExitScope();
            return builder.ToString();
        }

        // ==================== Управление областями видимости ====================

        private void EnterScope() => _scopes.Add(new List<string>());

        private void ExitScope() => _scopes.RemoveAt(_scopes.Count - 1);

        private void DeclareVar(string name) => _scopes[_scopes.Count - 1].Add(name);

        // Уникальное имя на основе случайной «основы» + (при необходимости) суффикса
        private string FreshName(string[] bases)
        {
            string baseName = bases[_random.Next(bases.Length)];
            string name = baseName;
            while (_usedNames.Contains(name))
            {
                name = baseName + _nameCounter++;
            }
            _usedNames.Add(name);
            return name;
        }

        // Все переменные, видимые в текущей точке (по всем активным областям)
        private List<string> InScopeVars()
        {
            var all = new List<string>();
            foreach (var scope in _scopes)
                all.AddRange(scope);
            return all;
        }

        // Скалярные переменные (не массивы) — безопасны для арифметики
        private List<string> InScopeScalars()
        {
            var result = new List<string>();
            foreach (string name in InScopeVars())
                if (!_arrayLengths.ContainsKey(name))
                    result.Add(name);
            return result;
        }

        private List<string> InScopeArrays()
        {
            var result = new List<string>();
            foreach (string name in InScopeVars())
                if (_arrayLengths.ContainsKey(name))
                    result.Add(name);
            return result;
        }

        // ==================== Генерация инструкций ====================

        private void GenerateBlock(StringBuilder builder, int count, int indentLevel)
        {
            string indent = Indent(indentLevel);

            for (int i = 0; i < count; i++)
            {
                int statementType = _random.Next(8);

                // На большой глубине — только простые инструкции (без новой вложенности)
                if (indentLevel > 2 && statementType > 2)
                    statementType = _random.Next(3);

                switch (statementType)
                {
                    case 0:
                        builder.AppendLine(GenerateVarDeclaration(indentLevel));
                        break;

                    case 1:
                        {
                            var scalars = InScopeScalars();
                            if (scalars.Count > 0)
                                builder.AppendLine($"{indent}{Pick(scalars)} = {GenerateExpression()};");
                            else
                                builder.AppendLine(GenerateVarDeclaration(indentLevel));
                        }
                        break;

                    case 2:
                        builder.AppendLine($"{indent}print {GeneratePrintExpression()};");
                        break;

                    case 3:
                        builder.AppendLine($"{indent}if ({GenerateCondition()}) {{");
                        EnterScope();
                        GenerateBlock(builder, _random.Next(1, 4), indentLevel + 1);
                        ExitScope();
                        if (_random.NextDouble() > 0.5)
                        {
                            builder.AppendLine($"{indent}}} else {{");
                            EnterScope();
                            GenerateBlock(builder, _random.Next(1, 3), indentLevel + 1);
                            ExitScope();
                        }
                        builder.AppendLine($"{indent}}}");
                        break;

                    case 4:
                        {
                            // Гарантированно завершающийся цикл: счётчик + инкремент в теле.
                            // (Случайные условия могли бы давать бесконечные циклы.)
                            string counter = FreshName(_varBaseNames);
                            DeclareVar(counter);
                            int limit = _random.Next(2, 5);
                            builder.AppendLine($"{indent}var {counter} = 0;");
                            builder.AppendLine($"{indent}while ({counter} < {limit}) {{");
                            EnterScope();
                            GenerateBlock(builder, _random.Next(1, 3), indentLevel + 1);
                            builder.AppendLine($"{Indent(indentLevel + 1)}{counter} = {counter} + 1;");
                            ExitScope();
                            builder.AppendLine($"{indent}}}");
                        }
                        break;

                    case 5:
                        // Вызов функции как инструкция (ЛР5)
                        if (_functions.Count > 0)
                            builder.AppendLine($"{indent}{GenerateCall()};");
                        else
                            builder.AppendLine($"{indent}print {GenerateExpression()};");
                        break;

                    case 6:
                        // Объявление нового массива (ЛР7)
                        builder.AppendLine(GenerateArrayDeclaration(indentLevel));
                        break;

                    case 7:
                        // Запись в элемент массива (ЛР7)
                        {
                            var arrays = InScopeArrays();
                            if (arrays.Count > 0)
                            {
                                string arr = Pick(arrays);
                                int idx = _random.Next(_arrayLengths[arr]);
                                builder.AppendLine($"{indent}{arr}[{idx}] = {GenerateExpression()};");
                            }
                            else
                            {
                                builder.AppendLine($"{indent}print {GenerateExpression()};");
                            }
                        }
                        break;
                }
            }
        }

        private string GenerateVarDeclaration(int indentLevel)
        {
            string name = FreshName(_varBaseNames);
            // Инициализатор генерируем ДО объявления переменной, чтобы она не могла
            // сослаться сама на себя (var y = ... y ...) — иначе семантика отвергнет.
            string init = GenerateExpression();
            DeclareVar(name);
            return $"{Indent(indentLevel)}var {name} = {init};";
        }

        private string GenerateArrayDeclaration(int indentLevel)
        {
            string name = FreshName(_varBaseNames);
            int length = _random.Next(3, 6);

            var elements = new List<string>();
            for (int i = 0; i < length; i++)
                elements.Add(_random.Next(1, 100).ToString());

            DeclareVar(name);
            _arrayLengths[name] = length;
            return $"{Indent(indentLevel)}var {name} = [{string.Join(", ", elements)}];";
        }

        // ==================== Генерация функций (ЛР5) ====================

        private void GenerateFunction(StringBuilder builder)
        {
            string name = FreshName(_funcBaseNames);
            int arity = _random.Next(1, 3);

            // Тело функции изолируем от глобальных переменных: оно использует
            // только свои параметры и локальные переменные (упрощает корректность по scope).
            var savedScopes = new List<List<string>>(_scopes);
            _scopes.Clear();
            EnterScope();

            var parameters = new List<string>();
            for (int i = 0; i < arity; i++)
            {
                string p = FreshName(_varBaseNames);
                parameters.Add(p);
                DeclareVar(p);
            }

            builder.AppendLine($"func {name}({string.Join(", ", parameters)}) {{");

            int bodyStatements = _random.Next(1, 3);
            GenerateBlock(builder, bodyStatements, 1);

            builder.AppendLine($"    return {GenerateExpression()};");
            builder.AppendLine("}");

            ExitScope();
            _scopes.Clear();
            _scopes.AddRange(savedScopes);

            _functions[name] = arity;
        }

        private string GenerateCall()
        {
            // Берём случайную функцию и подставляем нужное число числовых аргументов
            var names = new List<string>(_functions.Keys);
            string fn = Pick(names);
            int arity = _functions[fn];

            var args = new List<string>();
            for (int i = 0; i < arity; i++)
                args.Add(GenerateOperand());

            return $"{fn}({string.Join(", ", args)})";
        }

        // ==================== Генерация выражений ====================

        // Числовое (или «неизвестного» типа) выражение — безопасно для арифметики и присваивания
        private string GenerateExpression()
        {
            double roll = _random.NextDouble();

            // Иногда — вызов функции (результат «неизвестного» типа, семантика пропускает)
            if (_functions.Count > 0 && roll > 0.85)
                return GenerateCall();

            // Иногда — чтение из массива
            var arrays = InScopeArrays();
            if (arrays.Count > 0 && roll > 0.7)
            {
                string arr = Pick(arrays);
                int idx = _random.Next(_arrayLengths[arr]);
                return $"{arr}[{idx}]";
            }

            if (roll > 0.5)
                return GenerateOperand();

            // Бинарная арифметика
            string left = GenerateOperand();
            string right = GenerateOperand();

            if (_random.NextDouble() > 0.85)
            {
                // Деление — только на ненулевой литерал, чтобы не падать в рантайме
                return $"{left} / {_random.Next(1, 20)}";
            }

            string op = _mathOps[_random.Next(_mathOps.Length)];
            return $"{left} {op} {right}";
        }

        // Простой операнд: число или скалярная переменная
        private string GenerateOperand()
        {
            var scalars = InScopeScalars();
            if (scalars.Count > 0 && _random.NextDouble() > 0.5)
                return Pick(scalars);
            return _random.Next(1, 100).ToString();
        }

        // Выражение для print — иногда печатаем массив целиком, иначе обычное выражение
        private string GeneratePrintExpression()
        {
            var arrays = InScopeArrays();
            if (arrays.Count > 0 && _random.NextDouble() > 0.7)
                return Pick(arrays);
            return GenerateExpression();
        }

        private string GenerateCondition()
        {
            string condition = $"{GenerateOperand()} {_compareOps[_random.Next(_compareOps.Length)]} {GenerateOperand()}";

            if (_random.NextDouble() > 0.7)
            {
                string logicOp = _logicOps[_random.Next(_logicOps.Length)];
                string extra = $"{GenerateOperand()} {_compareOps[_random.Next(_compareOps.Length)]} {GenerateOperand()}";
                condition = $"({condition}) {logicOp} ({extra})";
            }

            return condition;
        }

        // ==================== Утилиты ====================

        private string Pick(List<string> items) => items[_random.Next(items.Count)];

        private static string Indent(int level) => new string(' ', level * 4);
    }
}
