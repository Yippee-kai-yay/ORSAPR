namespace GrommetPlugin.Model
{
    using System;

    /// <summary>
    /// Числовой геометрический параметр модели с границами из ТЗ.
    /// </summary>
    public class Parameter
    {
        /// <summary>
        /// Внутреннее поле текущего значения параметра.
        /// </summary>
        private double? _value;

        /// <summary>
        /// Создаёт параметр с заданными границами и значением по умолчанию.
        /// </summary>
        /// <param name="minValue">
        /// Минимально допустимое значение, мм.
        /// </param>
        /// <param name="maxValue">
        /// Максимально допустимое значение, мм.
        /// </param>
        /// <param name="defaultValue">
        /// Значение по умолчанию, мм.
        /// </param>
        public Parameter(
            double minValue,
            double maxValue,
            double defaultValue)
        {
            EnsureFinite(
                minValue,
                nameof(minValue),
                "Минимальное значение");
            EnsureFinite(
                maxValue,
                nameof(maxValue),
                "Максимальное значение");
            EnsureFinite(
                defaultValue,
                nameof(defaultValue),
                "Значение по умолчанию");

            if (minValue > maxValue)
            {
                throw new ArgumentException(
                    "Минимальное значение не может превышать максимальное.");
            }

            if (defaultValue < minValue || defaultValue > maxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(defaultValue),
                    "Значение по умолчанию вне допустимого диапазона.");
            }

            MinValue = minValue;
            MaxValue = maxValue;
            DefaultValue = defaultValue;
            _value = defaultValue;
        }

        /// <summary>
        /// Минимально допустимое значение параметра, мм.
        /// </summary>
        public double MinValue { get; }

        /// <summary>
        /// Максимально допустимое значение параметра, мм.
        /// </summary>
        public double MaxValue { get; }

        /// <summary>
        /// Значение параметра по умолчанию, мм.
        /// </summary>
        public double DefaultValue { get; }

        /// <summary>
        /// Текущее значение параметра (null, если поле пустое).
        /// </summary>
        public double? Value
        {
            get
            {
                return _value;
            }

            set
            {
                if (value.HasValue)
                {
                    EnsureFinite(
                        value.Value,
                        nameof(value),
                        "Значение параметра");
                }

                _value = value;
            }
        }

        /// <summary>
        /// Признак попадания значения в технологические пределы.
        /// </summary>
        public bool IsInRange =>
            _value.HasValue
            && _value.Value >= MinValue
            && _value.Value <= MaxValue;

        /// <summary>
        /// Сбрасывает текущее значение параметра к значению по умолчанию.
        /// </summary>
        public void Reset()
        {
            _value = DefaultValue;
        }

        /// <summary>
        /// Проверяет, что числовое значение является конечным.
        /// </summary>
        /// <param name="value">Проверяемое число.</param>
        /// <param name="parameterName">Имя аргумента для исключения.</param>
        /// <param name="description">Описание проверяемого значения.</param>
        private static void EnsureFinite(
            double value,
            string parameterName,
            string description)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException(
                    $"{description} должно быть конечным числом.",
                    parameterName);
            }
        }
    }
}
