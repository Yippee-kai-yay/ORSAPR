namespace GrommetPlugin.Model
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// Параметры модели заглушки, расчёт динамических границ и валидация.
    /// </summary>
    public class GrommetParameters
    {
        /// <summary>
        /// Минимальная разность диаметров D1 и D2 для опирания фланца, мм.
        /// </summary>
        public const double FlangeOverhangMargin = 8.0;

        /// <summary>
        /// Минимальная разность диаметров D2 и d для прочности стенки, мм.
        /// </summary>
        public const double MinWallDoubleThickness = 10.0;

        /// <summary>
        /// Допуск сравнения чисел с плавающей точкой для компенсации IEEE 754.
        /// </summary>
        private const double ComparisonTolerance = 1e-9;

        /// <summary>
        /// Словарь буквенных обозначений параметров для текстов ошибок.
        /// </summary>
        private static readonly Dictionary<ParameterType, string>
            _parameterSymbols = new Dictionary<ParameterType, string>
            {
                [ParameterType.FlangeDiameter] = "D1",
                [ParameterType.SeatDiameter] = "D2",
                [ParameterType.CableHoleDiameter] = "d",
                [ParameterType.TotalHeight] = "H",
                [ParameterType.FlangeThickness] = "h"
            };

        /// <summary>
        /// Словарь объектов изменяемых геометрических параметров.
        /// </summary>
        private readonly Dictionary<ParameterType, Parameter> _parameters;

        /// <summary>
        /// Инициализирует параметры заглушки значениями по умолчанию из ТЗ.
        /// </summary>
        public GrommetParameters()
        {
            _parameters = new Dictionary<ParameterType, Parameter>
            {
                [ParameterType.FlangeDiameter] =
                    new Parameter(50.0, 100.0, 70.0),
                [ParameterType.SeatDiameter] =
                    new Parameter(40.0, 90.0, 60.0),
                [ParameterType.CableHoleDiameter] =
                    new Parameter(15.0, 60.0, 35.0),
                [ParameterType.TotalHeight] =
                    new Parameter(12.0, 35.0, 20.0),
                [ParameterType.FlangeThickness] =
                    new Parameter(1.5, 5.0, 2.5)
            };

            LastValidationResult = Validate();
        }

        /// <summary>
        /// Внешний диаметр опорного фланца D1, мм.
        /// </summary>
        public double? FlangeDiameter
        {
            get => _parameters[ParameterType.FlangeDiameter].Value;
            set => SetParameterValue(ParameterType.FlangeDiameter, value);
        }

        /// <summary>
        /// Диаметр посадочного цилиндра D2, мм.
        /// </summary>
        public double? SeatDiameter
        {
            get => _parameters[ParameterType.SeatDiameter].Value;
            set => SetParameterValue(ParameterType.SeatDiameter, value);
        }

        /// <summary>
        /// Диаметр отверстия под кабели d, мм.
        /// </summary>
        public double? CableHoleDiameter
        {
            get => _parameters[ParameterType.CableHoleDiameter].Value;
            set => SetParameterValue(ParameterType.CableHoleDiameter, value);
        }

        /// <summary>
        /// Общая высота посадки изделия H, мм.
        /// </summary>
        public double? TotalHeight
        {
            get => _parameters[ParameterType.TotalHeight].Value;
            set => SetParameterValue(ParameterType.TotalHeight, value);
        }

        /// <summary>
        /// Толщина опорного буртика фланца h, мм.
        /// </summary>
        public double? FlangeThickness
        {
            get => _parameters[ParameterType.FlangeThickness].Value;
            set => SetParameterValue(ParameterType.FlangeThickness, value);
        }

        /// <summary>
        /// Динамическая нижняя граница внешнего диаметра фланца D1, мм.
        /// </summary>
        public double MinFlangeDiameter
        {
            get
            {
                Parameter flange = _parameters[ParameterType.FlangeDiameter];
                if (!SeatDiameter.HasValue)
                {
                    return flange.MinValue;
                }

                double calculated = SeatDiameter.Value + FlangeOverhangMargin;
                return Clamp(calculated, flange.MinValue, flange.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая нижняя граница посадочного диаметра D2, мм.
        /// </summary>
        public double MinSeatDiameter
        {
            get
            {
                Parameter seat = _parameters[ParameterType.SeatDiameter];
                if (!CableHoleDiameter.HasValue)
                {
                    return seat.MinValue;
                }

                double calculated =
                    CableHoleDiameter.Value + MinWallDoubleThickness;
                return Clamp(calculated, seat.MinValue, seat.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая верхняя граница посадочного диаметра D2, мм.
        /// </summary>
        public double MaxSeatDiameter
        {
            get
            {
                Parameter seat = _parameters[ParameterType.SeatDiameter];
                if (!FlangeDiameter.HasValue)
                {
                    return seat.MaxValue;
                }

                double calculated =
                    FlangeDiameter.Value - FlangeOverhangMargin;
                return Clamp(calculated, seat.MinValue, seat.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая верхняя граница диаметра выреза под кабели d, мм.
        /// </summary>
        public double MaxCableHoleDiameter
        {
            get
            {
                Parameter hole = _parameters[ParameterType.CableHoleDiameter];
                if (!SeatDiameter.HasValue)
                {
                    return hole.MaxValue;
                }

                double calculated =
                    SeatDiameter.Value - MinWallDoubleThickness;
                return Clamp(calculated, hole.MinValue, hole.MaxValue);
            }
        }

        /// <summary>
        /// Результат последней проверки, обновляемый при изменении свойств.
        /// </summary>
        public ValidationResult LastValidationResult { get; private set; }

        /// <summary>
        /// Возвращает true, если текущий набор параметров корректен.
        /// </summary>
        public bool IsValid => Validate().IsValid;

        /// <summary>
        /// Возвращает объект параметра по его типу.
        /// </summary>
        /// <param name="type">Идентификатор геометрического параметра.</param>
        /// <returns>
        /// Экземпляр <see cref="Parameter"/> для указанного типа.
        /// </returns>
        public Parameter GetParameter(ParameterType type)
        {
            return _parameters[type];
        }

        /// <summary>
        /// Задаёт значение параметра с проверкой конечности и валидацией.
        /// </summary>
        /// <param name="type">Идентификатор изменяемого параметра.</param>
        /// <param name="value">Новое значение параметра или null.</param>
        /// <returns>Актуальный результат комплексной валидации.</returns>
        public ValidationResult SetParameterValue(
            ParameterType type,
            double? value)
        {
            _parameters[type].Value = value;
            LastValidationResult = Validate();
            return LastValidationResult;
        }

        /// <summary>
        /// Выполняет трёхуровневую проверку всех параметров заглушки.
        /// </summary>
        /// <returns>
        /// Результат валидации со списком обнаруженных ошибок.
        /// </returns>
        public ValidationResult Validate()
        {
            var result = new ValidationResult();
            ValidatePresence(result);
            ValidateRanges(result);
            ValidateDependencies(result);
            return result;
        }

        /// <summary>
        /// Сбрасывает все параметры к значениям по умолчанию.
        /// </summary>
        public void ResetAll()
        {
            foreach (Parameter parameter in _parameters.Values)
            {
                parameter.Reset();
            }

            LastValidationResult = Validate();
        }

        /// <summary>
        /// Ограничивает вычисленное значение заданным диапазоном.
        /// </summary>
        /// <param name="value">Исходное число.</param>
        /// <param name="min">Нижняя граница диапазона.</param>
        /// <param name="max">Верхняя граница диапазона.</param>
        /// <returns>Значение, приведённое к отрезку [min; max].</returns>
        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        /// <summary>
        /// Форматирует вещественное число для вывода в сообщениях об ошибках.
        /// </summary>
        /// <param name="value">Форматируемое значение.</param>
        /// <returns>Строковое представление числа с точкой.</returns>
        private static string FormatNumber(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Проверяет наличие введённых значений для всех параметров.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 1.</param>
        private void ValidatePresence(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                if (!_parameters[pair.Key].Value.HasValue)
                {
                    result.AddError(
                        ValidationErrorType.EmptyOrInvalidFormat,
                        pair.Value,
                        pair.Key);
                }
            }
        }

        /// <summary>
        /// Проверяет попадание значений в технологические границы ТЗ.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 2.</param>
        private void ValidateRanges(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                Parameter parameter = _parameters[pair.Key];
                if (parameter.Value.HasValue && !parameter.IsInRange)
                {
                    string valueText = FormatNumber(parameter.Value.Value);
                    string minText = FormatNumber(parameter.MinValue);
                    string maxText = FormatNumber(parameter.MaxValue);
                    string message =
                        $"{pair.Value} ({valueText} мм) вне диапазона " +
                        $"[{minText}; {maxText}]";

                    result.AddError(
                        ValidationErrorType.OutOfRange,
                        message,
                        pair.Key);
                }
            }
        }

        /// <summary>
        /// Проверяет взаимные геометрические зависимости параметров.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 3.</param>
        private void ValidateDependencies(ValidationResult result)
        {
            double? d1 = FlangeDiameter;
            double? d2 = SeatDiameter;
            double? hole = CableHoleDiameter;
            double? totalHeight = TotalHeight;
            double? thickness = FlangeThickness;

            if (d1.HasValue && d2.HasValue)
            {
                double maxAllowedSeat = d1.Value - FlangeOverhangMargin;
                if (d2.Value > maxAllowedSeat + ComparisonTolerance)
                {
                    string message =
                        $"D2 ({FormatNumber(d2.Value)} мм) > " +
                        $"D1 - 8 ({FormatNumber(maxAllowedSeat)} мм)";

                    result.AddError(
                        ValidationErrorType.DependencyViolation,
                        message,
                        ParameterType.FlangeDiameter,
                        ParameterType.SeatDiameter);
                }
            }

            if (d2.HasValue && hole.HasValue)
            {
                double maxAllowedHole = d2.Value - MinWallDoubleThickness;
                if (hole.Value > maxAllowedHole + ComparisonTolerance)
                {
                    string message =
                        $"d ({FormatNumber(hole.Value)} мм) > " +
                        $"D2 - 10 ({FormatNumber(maxAllowedHole)} мм)";

                    result.AddError(
                        ValidationErrorType.DependencyViolation,
                        message,
                        ParameterType.SeatDiameter,
                        ParameterType.CableHoleDiameter);
                }
            }

            if (totalHeight.HasValue && thickness.HasValue)
            {
                double maxThickness = totalHeight.Value - ComparisonTolerance;
                if (thickness.Value >= maxThickness)
                {
                    string message =
                        $"толщина h ({FormatNumber(thickness.Value)} мм) " +
                        $">= высоте H ({FormatNumber(totalHeight.Value)} мм)";

                    result.AddError(
                        ValidationErrorType.DependencyViolation,
                        message,
                        ParameterType.TotalHeight,
                        ParameterType.FlangeThickness);
                }
            }
        }
    }
}
