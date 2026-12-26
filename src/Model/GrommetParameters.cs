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

        //TODO: XML-comments
        private const double ComparisonTolerance = 1e-9;

        //TODO: XML-comments
        private static readonly Dictionary<ParameterType, string>
            _parameterSymbols = new Dictionary<ParameterType, string>
            {
                [ParameterType.FlangeDiameter] = "D1",
                [ParameterType.SeatDiameter] = "D2",
                [ParameterType.CableHoleDiameter] = "d",
                [ParameterType.TotalHeight] = "H",
                [ParameterType.FlangeThickness] = "h"
            };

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
        }

        /// <summary>
        /// Внешний диаметр опорного фланца D1, мм.
        /// </summary>
        public double? FlangeDiameter
        {
            get => _parameters[ParameterType.FlangeDiameter].Value;
            //TODO: валидация?
            set => _parameters[ParameterType.FlangeDiameter].Value = value;
        }

        /// <summary>
        /// Диаметр посадочного цилиндра D2, мм.
        /// </summary>
        public double? SeatDiameter
        {
            get => _parameters[ParameterType.SeatDiameter].Value;
            //TODO: валидация?
            set => _parameters[ParameterType.SeatDiameter].Value = value;
        }

        /// <summary>
        /// Диаметр отверстия под кабели d, мм.
        /// </summary>
        public double? CableHoleDiameter
        {
            get => _parameters[ParameterType.CableHoleDiameter].Value;
            set => _parameters[ParameterType.CableHoleDiameter].Value = value;
        }

        /// <summary>
        /// Общая высота посадки изделия H, мм.
        /// </summary>
        public double? TotalHeight
        {
            get => _parameters[ParameterType.TotalHeight].Value;
            //TODO: валидация?
            set => _parameters[ParameterType.TotalHeight].Value = value;
        }

        /// <summary>
        /// Толщина опорного буртика фланца h, мм.
        /// </summary>
        public double? FlangeThickness
        {
            get => _parameters[ParameterType.FlangeThickness].Value;
            //TODO: валидация?
            set => _parameters[ParameterType.FlangeThickness].Value = value;
        }

        /// <summary>
        /// Динамическая нижняя граница внешнего диаметра фланца D1, мм.
        /// </summary>
        public double MinFlangeDiameter
        {
            get
            {
                Parameter flange = _parameters[ParameterType.FlangeDiameter];
                if (!HasFiniteValue(SeatDiameter))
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
                if (!HasFiniteValue(CableHoleDiameter))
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
                if (!HasFiniteValue(FlangeDiameter))
                {
                    return seat.MaxValue;
                }

                double calculated =
                    FlangeDiameter.Value - FlangeOverhangMargin;
                return Clamp(calculated, seat.MinValue, seat.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая верхняя граница диаметра отверстия под кабели d, мм.
        /// </summary>
        public double MaxCableHoleDiameter
        {
            get
            {
                Parameter hole = _parameters[ParameterType.CableHoleDiameter];
                if (!HasFiniteValue(SeatDiameter))
                {
                    return hole.MaxValue;
                }

                double calculated =
                    SeatDiameter.Value - MinWallDoubleThickness;
                return Clamp(calculated, hole.MinValue, hole.MaxValue);
            }
        }

        /// <summary>
        /// Возвращает true, если текущий набор параметров не содержит ошибок.
        /// </summary>
        public bool IsValid => Validate().IsValid;

        /// <summary>
        /// Возвращает объект параметра по его типу.
        /// </summary>
        /// <param name="type">Идентификатор геометрического параметра.</param>
        /// <returns>Экземпляр <see cref="Parameter"/> для указанного типа.</returns>
        public Parameter GetParameter(ParameterType type)
        {
            return _parameters[type];
        }

        /// <summary>
        /// Выполняет трёхуровневую проверку всех параметров заглушки.
        /// </summary>
        /// <returns>Результат валидации со списком обнаруженных ошибок.</returns>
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
        }

        //TODO: XML-comments
        private static bool HasFiniteValue(double? value)
        {
            return value.HasValue
                && !double.IsNaN(value.Value)
                && !double.IsInfinity(value.Value);
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static string FormatNumber(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void ValidatePresence(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                if (!HasFiniteValue(_parameters[pair.Key].Value))
                {
                    result.AddError(
                        ValidationErrorType.EmptyOrInvalidFormat,
                        pair.Value,
                        pair.Key);
                }
            }
        }

        private void ValidateRanges(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                Parameter parameter = _parameters[pair.Key];
                if (HasFiniteValue(parameter.Value) && !parameter.IsInRange)
                {
                    string message =
                        $"{pair.Value} ({FormatNumber(parameter.Value.Value)}" +
                        $" мм) вне диапазона " +
                        $"[{FormatNumber(parameter.MinValue)}; " +
                        $"{FormatNumber(parameter.MaxValue)}]";

                    result.AddError(
                        ValidationErrorType.OutOfRange,
                        message,
                        pair.Key);
                }
            }
        }

        private void ValidateDependencies(ValidationResult result)
        {
            double? d1 = FlangeDiameter;
            double? d2 = SeatDiameter;
            double? hole = CableHoleDiameter;
            double? totalHeight = TotalHeight;
            double? thickness = FlangeThickness;

            if (HasFiniteValue(d1)
                && HasFiniteValue(d2)
                && d2.Value > d1.Value - FlangeOverhangMargin + ComparisonTolerance)
            {
                double limit = d1.Value - FlangeOverhangMargin;
                string message =
                    $"D2 ({FormatNumber(d2.Value)} мм) > " +
                    $"D1 - 8 ({FormatNumber(limit)} мм)";

                result.AddError(
                    ValidationErrorType.DependencyViolation,
                    message,
                    ParameterType.FlangeDiameter,
                    ParameterType.SeatDiameter);
            }

            if (HasFiniteValue(d2)
                && HasFiniteValue(hole)
                && hole.Value > d2.Value - MinWallDoubleThickness + ComparisonTolerance)
            {
                double limit = d2.Value - MinWallDoubleThickness;
                string message =
                    $"d ({FormatNumber(hole.Value)} мм) > " +
                    $"D2 - 10 ({FormatNumber(limit)} мм)";

                result.AddError(
                    ValidationErrorType.DependencyViolation,
                    message,
                    ParameterType.SeatDiameter,
                    ParameterType.CableHoleDiameter);
            }

            if (HasFiniteValue(totalHeight)
                && HasFiniteValue(thickness)
                && thickness.Value >= totalHeight.Value - ComparisonTolerance)
            {
                string message =
                    $"толщина h ({FormatNumber(thickness.Value)} мм) >= " +
                    $"высоте H ({FormatNumber(totalHeight.Value)} мм)";

                result.AddError(
                    ValidationErrorType.DependencyViolation,
                    message,
                    ParameterType.TotalHeight,
                    ParameterType.FlangeThickness);
            }
        }
    }
}
