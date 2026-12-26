namespace GrommetPlugin.Model
{
    using System;

    /// <summary>
    /// Числовой геометрический параметр модели с технологическими границами.
    /// </summary>
    public class Parameter
    {
        //TODO: XML-comments
        private double? _value;

        /// <summary>
        /// Создаёт параметр с заданными границами и значением по умолчанию.
        /// </summary>
        /// <param name="minValue">Минимально допустимое значение, мм.</param>
        /// <param name="maxValue">Максимально допустимое значение, мм.</param>
        /// <param name="defaultValue">Значение по умолчанию, мм.</param>
        public Parameter(
            double minValue,
            double maxValue,
            double defaultValue)
        {
            if (double.IsNaN(minValue) || double.IsInfinity(minValue))
            {
                throw new ArgumentException(
                    "Минимальное значение должно быть конечным числом.",
                    nameof(minValue));
            }

            if (double.IsNaN(maxValue) || double.IsInfinity(maxValue))
            {
                throw new ArgumentException(
                    "Максимальное значение должно быть конечным числом.",
                    nameof(maxValue));
            }

            if (double.IsNaN(defaultValue) || double.IsInfinity(defaultValue))
            {
                throw new ArgumentException(
                    "Значение по умолчанию должно быть конечным числом.",
                    nameof(defaultValue));
            }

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
        /// Текущее значение параметра (null, если поле пустое или не число).
        /// </summary>
        public double? Value
        {
            get => _value;
            set => _value = value;
        }

        /// <summary>
        /// Признак того, что значение задано и входит в технологические пределы.
        /// </summary>
        public bool IsInRange =>
            _value.HasValue
            && !double.IsNaN(_value.Value)
            && !double.IsInfinity(_value.Value)
            && _value.Value >= MinValue
            && _value.Value <= MaxValue;

        /// <summary>
        /// Сбрасывает текущее значение параметра к значению по умолчанию.
        /// </summary>
        public void Reset()
        {
            _value = DefaultValue;
        }
    }
}
