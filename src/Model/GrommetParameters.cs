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
        /// Максимальное отношение ширины паза b к диаметру выреза d.
        /// </summary>
        public const double BrushSlotWidthRatio = 0.5;

        /// <summary>
        /// Максимальное отношение радиуса скругления R к толщине бортика h.
        /// </summary>
        public const double FilletThicknessRatio = 0.5;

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
                [ParameterType.FlangeThickness] = "h",
                [ParameterType.SectorAngle] = "α",
                [ParameterType.BrushSlotWidth] = "b",
                [ParameterType.FlangeFilletRadius] = "R"
            };

        /// <summary>
        /// Словарь объектов изменяемых геометрических параметров.
        /// </summary>
        private readonly Dictionary<ParameterType, Parameter> _parameters;

        /// <summary>
        /// Выбранное конструктивное исполнение заглушки.
        /// </summary>
        private GrommetType _type;

        /// <summary>
        /// Признак включения скругления наружной верхней кромки фланца.
        /// </summary>
        private bool _isFilletEnabled;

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
                    new Parameter(1.5, 5.0, 2.5),
                [ParameterType.SectorAngle] =
                    new Parameter(30.0, 180.0, 90.0),
                [ParameterType.BrushSlotWidth] =
                    new Parameter(6.0, 25.0, 12.0),
                [ParameterType.FlangeFilletRadius] =
                    new Parameter(0.5, 2.5, 1.0)
            };

            _type = GrommetType.Standard;
            _isFilletEnabled = false;
            LastValidationResult = Validate();
        }

        /// <summary>
        /// Конструктивное исполнение заглушки.
        /// </summary>
        public GrommetType Type
        {
            get
            {
                return _type;
            }

            set
            {
                if (!Enum.IsDefined(typeof(GrommetType), value))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Неизвестный тип конструкции заглушки.");
                }

                _type = value;
                LastValidationResult = Validate();
            }
        }

        /// <summary>
        /// Признак включения скругления верхней наружной кромки фланца.
        /// </summary>
        public bool IsFilletEnabled
        {
            get
            {
                return _isFilletEnabled;
            }

            set
            {
                _isFilletEnabled = value;
                LastValidationResult = Validate();
            }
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
        /// Угол секторного выреза поворотной крышки α, град.
        /// </summary>
        public double? SectorAngle
        {
            get => _parameters[ParameterType.SectorAngle].Value;
            set => SetParameterValue(ParameterType.SectorAngle, value);
        }

        /// <summary>
        /// Ширина прямоугольного паза щёточного ввода b, мм.
        /// </summary>
        public double? BrushSlotWidth
        {
            get => _parameters[ParameterType.BrushSlotWidth].Value;
            set => SetParameterValue(ParameterType.BrushSlotWidth, value);
        }

        /// <summary>
        /// Радиус скругления наружной верхней кромки фланца R, мм.
        /// </summary>
        public double? FlangeFilletRadius
        {
            get => _parameters[ParameterType.FlangeFilletRadius].Value;
            set => SetParameterValue(ParameterType.FlangeFilletRadius, value);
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
        /// Динамическая нижняя граница диаметра выреза под кабели d, мм.
        /// </summary>
        public double MinCableHoleDiameter
        {
            get
            {
                Parameter hole = _parameters[ParameterType.CableHoleDiameter];
                if (_type != GrommetType.BrushEntry
                    || !BrushSlotWidth.HasValue)
                {
                    return hole.MinValue;
                }

                double calculated =
                    BrushSlotWidth.Value / BrushSlotWidthRatio;
                return Clamp(calculated, hole.MinValue, hole.MaxValue);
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
        /// Динамическая верхняя граница ширины паза щёточного ввода b, мм.
        /// </summary>
        public double MaxBrushSlotWidth
        {
            get
            {
                Parameter slot = _parameters[ParameterType.BrushSlotWidth];
                if (!CableHoleDiameter.HasValue)
                {
                    return slot.MaxValue;
                }

                double calculated =
                    CableHoleDiameter.Value * BrushSlotWidthRatio;
                return Clamp(calculated, slot.MinValue, slot.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая нижняя граница толщины опорного буртика h, мм.
        /// </summary>
        public double MinFlangeThickness
        {
            get
            {
                Parameter thickness =
                    _parameters[ParameterType.FlangeThickness];
                if (!_isFilletEnabled || !FlangeFilletRadius.HasValue)
                {
                    return thickness.MinValue;
                }

                double calculated =
                    FlangeFilletRadius.Value / FilletThicknessRatio;
                return Clamp(
                    calculated,
                    thickness.MinValue,
                    thickness.MaxValue);
            }
        }

        /// <summary>
        /// Динамическая верхняя граница радиуса скругления фланца R, мм.
        /// </summary>
        public double MaxFilletRadius
        {
            get
            {
                Parameter fillet =
                    _parameters[ParameterType.FlangeFilletRadius];
                if (!FlangeThickness.HasValue)
                {
                    return fillet.MaxValue;
                }

                double calculated =
                    FlangeThickness.Value * FilletThicknessRatio;
                return Clamp(calculated, fillet.MinValue, fillet.MaxValue);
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
        /// Определяет, участвует ли параметр в текущей конфигурации заглушки.
        /// </summary>
        /// <param name="type">Проверяемый параметр.</param>
        /// <returns>
        /// <c>true</c>, если параметр активен и подлежит проверке.
        /// </returns>
        public bool IsParameterActive(ParameterType type)
        {
            switch (type)
            {
                case ParameterType.SectorAngle:
                    return _type == GrommetType.SwivelCover;
                case ParameterType.BrushSlotWidth:
                    return _type == GrommetType.BrushEntry;
                case ParameterType.FlangeFilletRadius:
                    return _isFilletEnabled;
                default:
                    return true;
            }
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
        /// Выполняет трёхуровневую проверку всех активных параметров.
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
        /// Сбрасывает все параметры и опции к значениям по умолчанию.
        /// </summary>
        public void ResetAll()
        {
            foreach (Parameter parameter in _parameters.Values)
            {
                parameter.Reset();
            }

            _type = GrommetType.Standard;
            _isFilletEnabled = false;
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
        /// Возвращает обозначение единицы измерения для указанного параметра.
        /// </summary>
        /// <param name="type">Тип параметра.</param>
        /// <returns>Суффикс единицы измерения.</returns>
        private static string GetParameterUnit(ParameterType type)
        {
            return type == ParameterType.SectorAngle ? "°" : " мм";
        }

        /// <summary>
        /// Проверяет наличие введённых значений для всех активных параметров.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 1.</param>
        private void ValidatePresence(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                if (!IsParameterActive(pair.Key))
                {
                    continue;
                }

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
        /// Проверяет попадание активных параметров в допустимые пределы.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 2.</param>
        private void ValidateRanges(ValidationResult result)
        {
            foreach (KeyValuePair<ParameterType, string> pair in
                _parameterSymbols)
            {
                if (!IsParameterActive(pair.Key))
                {
                    continue;
                }

                Parameter parameter = _parameters[pair.Key];
                if (parameter.Value.HasValue && !parameter.IsInRange)
                {
                    string valueText = FormatNumber(parameter.Value.Value);
                    string minText = FormatNumber(parameter.MinValue);
                    string maxText = FormatNumber(parameter.MaxValue);
                    string unit = GetParameterUnit(pair.Key);
                    string message =
                        $"{pair.Value} ({valueText}{unit}) вне диапазона " +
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
            ValidateBaseDependencies(result);
            ValidateOptionalDependencies(result);
        }

        /// <summary>
        /// Проверяет базовые геометрические зависимости ТЗ.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 3.</param>
        private void ValidateBaseDependencies(ValidationResult result)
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

        /// <summary>
        /// Проверяет зависимости дополнительных опций ЛР №5.
        /// </summary>
        /// <param name="result">Объект для регистрации ошибок типа 3.</param>
        private void ValidateOptionalDependencies(ValidationResult result)
        {
            double? hole = CableHoleDiameter;
            double? slotWidth = BrushSlotWidth;
            double? thickness = FlangeThickness;
            double? filletRadius = FlangeFilletRadius;

            if (_type == GrommetType.BrushEntry
                && hole.HasValue
                && slotWidth.HasValue)
            {
                double maxAllowedSlot = hole.Value * BrushSlotWidthRatio;
                if (slotWidth.Value > maxAllowedSlot + ComparisonTolerance)
                {
                    string message =
                        $"b ({FormatNumber(slotWidth.Value)} мм) > " +
                        $"d / 2 ({FormatNumber(maxAllowedSlot)} мм)";

                    result.AddError(
                        ValidationErrorType.DependencyViolation,
                        message,
                        ParameterType.CableHoleDiameter,
                        ParameterType.BrushSlotWidth);
                }
            }

            if (_isFilletEnabled
                && thickness.HasValue
                && filletRadius.HasValue)
            {
                double maxAllowedRadius =
                    thickness.Value * FilletThicknessRatio;
                if (filletRadius.Value
                    > maxAllowedRadius + ComparisonTolerance)
                {
                    string message =
                        $"R ({FormatNumber(filletRadius.Value)} мм) > " +
                        $"h / 2 ({FormatNumber(maxAllowedRadius)} мм)";

                    result.AddError(
                        ValidationErrorType.DependencyViolation,
                        message,
                        ParameterType.FlangeThickness,
                        ParameterType.FlangeFilletRadius);
                }
            }
        }
    }
}
