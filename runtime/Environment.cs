using System;
using System.Collections.Generic;

namespace Lab1
{
    // Ошибка времени выполнения (ЛР4)
    public class RuntimeError : Exception
    {
        public RuntimeError(string message) : base(message) { }
    }

    // Среда выполнения — таблица переменных с цепочкой родительских областей видимости.
    // Используется и для блоков ({...}), и для изолированных кадров вызова функций (ЛР5).
    public class Environment
    {
        private readonly Dictionary<string, object?> values = new();
        private readonly Environment? parent;

        public Environment(Environment? parent = null)
        {
            this.parent = parent;
        }

        // Объявить новую переменную в текущей области
        public void Define(string name, object? value)
        {
            values[name] = value;
        }

        // Прочитать значение переменной, поднимаясь по цепочке областей видимости
        public object? Get(string name)
        {
            if (values.TryGetValue(name, out object? value))
            {
                return value;
            }
            if (parent != null)
            {
                return parent.Get(name);
            }
            throw new RuntimeError($"Обращение к необъявленной переменной '{name}'");
        }

        // Присвоить значение существующей переменной (ищем, где она объявлена)
        public void Assign(string name, object? value)
        {
            if (values.ContainsKey(name))
            {
                values[name] = value;
                return;
            }
            if (parent != null)
            {
                parent.Assign(name, value);
                return;
            }
            throw new RuntimeError($"Присваивание необъявленной переменной '{name}'");
        }
    }
}
