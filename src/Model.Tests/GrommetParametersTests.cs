namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public class GrommetParametersTests
    {
        [TestCase(
            TestName = "Конструктор: значения по умолчанию и опции валидны")]
        public void Constructor_SetsDefaultValuesAndIsValid()
        {
            var parameters = new GrommetParameters();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.Type, Is.EqualTo(GrommetType.Standard));
                Assert.That(parameters.IsFilletEnabled, Is.False);
                Assert.That(parameters.FlangeDiameter, Is.EqualTo(70.0));
                Assert.That(parameters.SeatDiameter, Is.EqualTo(60.0));
                Assert.That(parameters.CableHoleDiameter, Is.EqualTo(35.0));
                Assert.That(parameters.TotalHeight, Is.EqualTo(20.0));
                Assert.That(parameters.FlangeThickness, Is.EqualTo(2.5));
                Assert.That(parameters.SectorAngle, Is.EqualTo(90.0));
                Assert.That(parameters.BrushSlotWidth, Is.EqualTo(12.0));
                Assert.That(parameters.FlangeFilletRadius, Is.EqualTo(1.0));
                Assert.That(parameters.IsValid, Is.True);
                Assert.That(parameters.LastValidationResult.IsValid, Is.True);
            });
        }

        [TestCase(
            ParameterType.FlangeDiameter,
            50.0,
            100.0,
            TestName = "GetParameter: границы D1 из ТЗ")]
        [TestCase(
            ParameterType.SeatDiameter,
            40.0,
            90.0,
            TestName = "GetParameter: границы D2 из ТЗ")]
        [TestCase(
            ParameterType.CableHoleDiameter,
            15.0,
            60.0,
            TestName = "GetParameter: границы d из ТЗ")]
        [TestCase(
            ParameterType.TotalHeight,
            12.0,
            35.0,
            TestName = "GetParameter: границы H из ТЗ")]
        [TestCase(
            ParameterType.FlangeThickness,
            1.5,
            5.0,
            TestName = "GetParameter: границы h из ТЗ")]
        [TestCase(
            ParameterType.SectorAngle,
            30.0,
            180.0,
            TestName = "GetParameter: границы угла сектора α")]
        [TestCase(
            ParameterType.BrushSlotWidth,
            6.0,
            25.0,
            TestName = "GetParameter: границы ширины паза b")]
        [TestCase(
            ParameterType.FlangeFilletRadius,
            0.5,
            2.5,
            TestName = "GetParameter: границы радиуса скругления R")]
        public void GetParameter_ReturnsConfiguredBounds(
            ParameterType type,
            double expectedMin,
            double expectedMax)
        {
            var parameters = new GrommetParameters();
            Parameter parameter = parameters.GetParameter(type);

            Assert.Multiple(() =>
            {
                Assert.That(parameter.MinValue, Is.EqualTo(expectedMin));
                Assert.That(parameter.MaxValue, Is.EqualTo(expectedMax));
            });
        }

        [TestCase(
            TestName = "Сеттер Type: неизвестное значение кидает исключение")]
        public void TypeSetter_InvalidEnumValue_ThrowsArgumentOutOfRange()
        {
            var parameters = new GrommetParameters();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => parameters.Type = (GrommetType)999);
        }

        [TestCase(
            double.NaN,
            TestName = "Сеттер свойства: NaN выбрасывает исключение")]
        [TestCase(
            double.PositiveInfinity,
            TestName = "Сеттер свойства: +Infinity выбрасывает исключение")]
        [TestCase(
            double.NegativeInfinity,
            TestName = "Сеттер свойства: -Infinity выбрасывает исключение")]
        public void Setter_NonFiniteValue_ThrowsArgumentException(
            double invalidValue)
        {
            var parameters = new GrommetParameters();

            Assert.Throws<ArgumentException>(
                () => parameters.FlangeDiameter = invalidValue);
        }

        [TestCase(
            TestName = "SetParameterValue: сразу обновляет валидацию")]
        public void SetParameterValue_UpdatesValueAndLastValidationResult()
        {
            var parameters = new GrommetParameters();

            ValidationResult invalid = parameters.SetParameterValue(
                ParameterType.FlangeDiameter,
                40.0);
            ValidationResult valid = parameters.SetParameterValue(
                ParameterType.FlangeDiameter,
                70.0);

            Assert.Multiple(() =>
            {
                Assert.That(invalid.IsValid, Is.False);
                Assert.That(valid.IsValid, Is.True);
                Assert.That(parameters.LastValidationResult.IsValid, Is.True);
            });
        }

        [TestCase(
            TestName = "Динамические границы: базовые параметры и опции")]
        public void DynamicBounds_StandardClampedAndNull_ComputeExpected()
        {
            var parameters = new GrommetParameters();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(68.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(45.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(62.0));
                Assert.That(
                    parameters.MinCableHoleDiameter,
                    Is.EqualTo(15.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(50.0));
                Assert.That(parameters.MaxBrushSlotWidth, Is.EqualTo(17.5));
                Assert.That(parameters.MinFlangeThickness, Is.EqualTo(1.5));
                Assert.That(parameters.MaxFilletRadius, Is.EqualTo(1.25));
            });

            parameters.Type = GrommetType.BrushEntry;
            parameters.IsFilletEnabled = true;

            Assert.Multiple(() =>
            {
                Assert.That(
                    parameters.MinCableHoleDiameter,
                    Is.EqualTo(24.0));
                Assert.That(parameters.MinFlangeThickness, Is.EqualTo(2.0));
            });

            parameters.FlangeDiameter = null;
            parameters.SeatDiameter = null;
            parameters.CableHoleDiameter = null;
            parameters.FlangeThickness = null;
            parameters.BrushSlotWidth = null;
            parameters.FlangeFilletRadius = null;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(40.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(
                    parameters.MinCableHoleDiameter,
                    Is.EqualTo(15.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(60.0));
                Assert.That(parameters.MaxBrushSlotWidth, Is.EqualTo(25.0));
                Assert.That(parameters.MinFlangeThickness, Is.EqualTo(1.5));
                Assert.That(parameters.MaxFilletRadius, Is.EqualTo(2.5));
            });

            parameters.FlangeDiameter = 50.0;
            parameters.SeatDiameter = 40.0;
            parameters.CableHoleDiameter = 40.0;
            parameters.BrushSlotWidth = 6.0;
            parameters.FlangeThickness = 1.5;
            parameters.FlangeFilletRadius = 0.5;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(42.0));
                Assert.That(
                    parameters.MinCableHoleDiameter,
                    Is.EqualTo(15.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(30.0));
                Assert.That(parameters.MaxBrushSlotWidth, Is.EqualTo(20.0));
                Assert.That(parameters.MinFlangeThickness, Is.EqualTo(1.5));
                Assert.That(parameters.MaxFilletRadius, Is.EqualTo(0.75));
            });

            parameters.FlangeDiameter = 120.0;
            parameters.SeatDiameter = 95.0;
            parameters.CableHoleDiameter = 85.0;
            parameters.BrushSlotWidth = 40.0;
            parameters.FlangeThickness = 8.0;
            parameters.FlangeFilletRadius = 4.0;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(100.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(90.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(
                    parameters.MinCableHoleDiameter,
                    Is.EqualTo(60.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(60.0));
                Assert.That(parameters.MaxBrushSlotWidth, Is.EqualTo(25.0));
                Assert.That(parameters.MinFlangeThickness, Is.EqualTo(5.0));
                Assert.That(parameters.MaxFilletRadius, Is.EqualTo(2.5));
            });
        }

        [TestCase(
            TestName = "Неактивные доп. параметры не вызывают ошибок")]
        public void Validate_InvalidInactiveOptionalParams_RemainsValid()
        {
            var parameters = new GrommetParameters
            {
                SectorAngle = null,
                BrushSlotWidth = 100.0,
                FlangeFilletRadius = null
            };

            Assert.That(parameters.IsValid, Is.True);
        }

        [TestCase(
            TestName = "Валидация: несколько пустых полей (ошибка типа 1)")]
        public void Validate_MultipleMissingValues_ReportsType1ForAllMissing()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = null,
                TotalHeight = null
            };

            ValidationResult result = parameters.Validate();

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.EmptyOrInvalidFormat),
                    Is.EqualTo(new[] { "D1", "H" }));
                Assert.That(
                    result.GetMessagesByType(ValidationErrorType.OutOfRange),
                    Is.Empty);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation),
                    Is.Empty);
            });
        }

        [TestCase(
            ParameterType.FlangeDiameter,
            TestName = "Пропуск одного поля: D1 = null")]
        [TestCase(
            ParameterType.SeatDiameter,
            TestName = "Пропуск одного поля: D2 = null")]
        [TestCase(
            ParameterType.CableHoleDiameter,
            TestName = "Пропуск одного поля: d = null")]
        [TestCase(
            ParameterType.TotalHeight,
            TestName = "Пропуск одного поля: H = null")]
        [TestCase(
            ParameterType.FlangeThickness,
            TestName = "Пропуск одного поля: h = null")]
        public void Validate_SingleMissingParameter_SkipsRelatedDependencies(
            ParameterType parameterType)
        {
            var parameters = new GrommetParameters();
            ValidationResult result =
                parameters.SetParameterValue(parameterType, null);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.HasErrorFor(parameterType), Is.True);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.EmptyOrInvalidFormat).Count,
                    Is.EqualTo(1));
                Assert.That(
                    result.GetMessagesByType(ValidationErrorType.OutOfRange),
                    Is.Empty);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation),
                    Is.Empty);
            });
        }

        [TestCase(
            TestName = "Пропуск доп. параметров при активных опциях")]
        public void Validate_MissingActiveOptionalParameters_ReportsType1()
        {
            var swivel = new GrommetParameters
            {
                Type = GrommetType.SwivelCover,
                SectorAngle = null
            };
            var brushNullSlot = new GrommetParameters
            {
                Type = GrommetType.BrushEntry,
                BrushSlotWidth = null
            };
            var brushNullHole = new GrommetParameters
            {
                Type = GrommetType.BrushEntry,
                CableHoleDiameter = null
            };
            var filletNullRadius = new GrommetParameters
            {
                IsFilletEnabled = true,
                FlangeFilletRadius = null
            };
            var filletNullThickness = new GrommetParameters
            {
                IsFilletEnabled = true,
                FlangeThickness = null
            };

            Assert.Multiple(() =>
            {
                Assert.That(
                    swivel.LastValidationResult.HasErrorFor(
                        ParameterType.SectorAngle),
                    Is.True);
                Assert.That(
                    brushNullSlot.LastValidationResult.HasErrorFor(
                        ParameterType.BrushSlotWidth),
                    Is.True);
                Assert.That(
                    brushNullHole.LastValidationResult.HasErrorFor(
                        ParameterType.CableHoleDiameter),
                    Is.True);
                Assert.That(
                    filletNullRadius.LastValidationResult.HasErrorFor(
                        ParameterType.FlangeFilletRadius),
                    Is.True);
                Assert.That(
                    filletNullThickness.LastValidationResult.HasErrorFor(
                        ParameterType.FlangeThickness),
                    Is.True);
            });
        }

        [TestCase(
            ParameterType.FlangeDiameter,
            49.9,
            TestName = "Выход за предел: D1 ниже минимума")]
        [TestCase(
            ParameterType.FlangeDiameter,
            100.1,
            TestName = "Выход за предел: D1 выше максимума")]
        [TestCase(
            ParameterType.SeatDiameter,
            39.9,
            TestName = "Выход за предел: D2 ниже минимума")]
        [TestCase(
            ParameterType.SeatDiameter,
            90.1,
            TestName = "Выход за предел: D2 выше максимума")]
        [TestCase(
            ParameterType.CableHoleDiameter,
            14.9,
            TestName = "Выход за предел: d ниже минимума")]
        [TestCase(
            ParameterType.CableHoleDiameter,
            60.1,
            TestName = "Выход за предел: d выше максимума")]
        [TestCase(
            ParameterType.TotalHeight,
            11.9,
            TestName = "Выход за предел: H ниже минимума")]
        [TestCase(
            ParameterType.TotalHeight,
            35.1,
            TestName = "Выход за предел: H выше максимума")]
        [TestCase(
            ParameterType.FlangeThickness,
            1.4,
            TestName = "Выход за предел: h ниже минимума")]
        [TestCase(
            ParameterType.FlangeThickness,
            5.1,
            TestName = "Выход за предел: h выше максимума")]
        public void Validate_OutOfRangeParameter_ReportsType2Error(
            ParameterType type,
            double value)
        {
            var parameters = new GrommetParameters();
            ValidationResult result =
                parameters.SetParameterValue(type, value);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.HasErrorFor(type), Is.True);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.OutOfRange).Count,
                    Is.EqualTo(1));
            });
        }

        [TestCase(
            29.9,
            TestName = "Выход за предел: угол сектора α < 30°")]
        [TestCase(
            180.1,
            TestName = "Выход за предел: угол сектора α > 180°")]
        public void Validate_SectorAngleOutOfRange_ReportsDegreeError(
            double angle)
        {
            var parameters = new GrommetParameters
            {
                Type = GrommetType.SwivelCover,
                SectorAngle = angle
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.HasErrorFor(ParameterType.SectorAngle),
                    Is.True);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.OutOfRange)[0],
                    Does.Contain("°"));
            });
        }

        [TestCase(
            5.9,
            TestName = "Выход за предел: ширина паза b < 6 мм")]
        [TestCase(
            25.1,
            TestName = "Выход за предел: ширина паза b > 25 мм")]
        public void Validate_BrushSlotWidthOutOfRange_ReportsType2Error(
            double slotWidth)
        {
            var parameters = new GrommetParameters
            {
                Type = GrommetType.BrushEntry,
                CableHoleDiameter = 60.0,
                SeatDiameter = 70.0,
                FlangeDiameter = 80.0,
                BrushSlotWidth = slotWidth
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.HasErrorFor(ParameterType.BrushSlotWidth),
                    Is.True);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.OutOfRange).Count,
                    Is.EqualTo(1));
            });
        }

        [TestCase(
            0.4,
            TestName = "Выход за предел: радиус скругления R < 0.5 мм")]
        [TestCase(
            2.6,
            TestName = "Выход за предел: радиус скругления R > 2.5 мм")]
        public void Validate_FilletRadiusOutOfRange_ReportsType2Error(
            double radius)
        {
            var parameters = new GrommetParameters
            {
                FlangeThickness = 5.0,
                IsFilletEnabled = true,
                FlangeFilletRadius = radius
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeFilletRadius),
                    Is.True);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.OutOfRange).Count,
                    Is.EqualTo(1));
            });
        }

        [TestCase(
            TestName = "Нарушение базовых и опциональных зависимостей")]
        public void Validate_DependencyViolations_ReportsAllRules()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = 70.0,
                SeatDiameter = 63.0,
                CableHoleDiameter = 54.0,
                TotalHeight = 12.0,
                FlangeThickness = 12.0,
                Type = GrommetType.BrushEntry,
                BrushSlotWidth = 28.0,
                IsFilletEnabled = true,
                FlangeFilletRadius = 7.0
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation).Count,
                    Is.EqualTo(5));
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.SeatDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.CableHoleDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.TotalHeight),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeThickness),
                    Is.True);
            });
        }

        [TestCase(
            TestName = "Зависимости ЛР №5: b > d / 2 и R > h / 2")]
        public void Validate_OptionalDependencyViolations_HighlightsPairs()
        {
            var parameters = new GrommetParameters
            {
                CableHoleDiameter = 20.0,
                Type = GrommetType.BrushEntry,
                BrushSlotWidth = 10.1,
                FlangeThickness = 1.5,
                IsFilletEnabled = true,
                FlangeFilletRadius = 0.8
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation).Count,
                    Is.EqualTo(2));
                Assert.That(
                    result.HasErrorFor(ParameterType.CableHoleDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.BrushSlotWidth),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeThickness),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeFilletRadius),
                    Is.True);
            });
        }

        [TestCase(
            TestName = "Комбинация всех 3 типов ошибок (сценарий рис. 3.3)")]
        public void Validate_CombinedThreeErrorTypes_MatchesDesignExample()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = 70.0,
                SeatDiameter = 68.0,
                CableHoleDiameter = 65.0,
                TotalHeight = null,
                FlangeThickness = 2.5
            };

            ValidationResult result = parameters.Validate();

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.EmptyOrInvalidFormat).Count,
                    Is.EqualTo(1));
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.OutOfRange).Count,
                    Is.EqualTo(1));
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation).Count,
                    Is.EqualTo(2));
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeThickness),
                    Is.False);
            });
        }

        [TestCase(
            50.0,
            40.0,
            15.0,
            12.0,
            1.5,
            TestName = "Крайняя конфигурация: минимум по ТЗ")]
        [TestCase(
            50.0,
            42.0,
            32.0,
            12.0,
            5.0,
            TestName = "Крайняя конфигурация: мин. D1, макс. D2 и d")]
        [TestCase(
            100.0,
            90.0,
            60.0,
            35.0,
            5.0,
            TestName = "Крайняя конфигурация: максимум по ТЗ")]
        [TestCase(
            100.0,
            40.0,
            15.0,
            35.0,
            1.5,
            TestName = "Крайняя конфигурация: макс. буртик, мин. d")]
        [TestCase(
            78.0,
            70.0,
            60.0,
            12.0,
            5.0,
            TestName = "Крайняя конфигурация: макс. d = 60 при D2 = 70")]
        [TestCase(
            64.1,
            56.1,
            46.1,
            20.0,
            2.5,
            TestName = "Граница IEEE 754: 64.1 / 56.1 / 46.1")]
        [TestCase(
            64.6,
            56.6,
            46.6,
            20.0,
            2.5,
            TestName = "Граница IEEE 754: 64.6 / 56.6 / 46.6")]
        [TestCase(
            64.02,
            56.02,
            46.02,
            20.0,
            2.5,
            TestName = "Граница IEEE 754: 64.02 / 56.02 / 46.02")]
        [TestCase(
            50.3,
            40.3,
            30.3,
            20.0,
            2.5,
            TestName = "Граница IEEE 754: 50.3 / 40.3 / 30.3")]
        [TestCase(
            74.1,
            64.1,
            54.1,
            20.0,
            2.5,
            TestName = "Граница IEEE 754: 74.1 / 64.1 / 54.1")]
        public void Validate_ValidExtremesAndIeee754Boundaries_IsValid(
            double d1,
            double d2,
            double d,
            double height,
            double thickness)
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = d1,
                SeatDiameter = d2,
                CableHoleDiameter = d,
                TotalHeight = height,
                FlangeThickness = thickness
            };

            Assert.That(parameters.IsValid, Is.True);
        }

        [TestCase(
            GrommetType.SwivelCover,
            30.0,
            12.0,
            15.0,
            1.5,
            0.75,
            TestName = "Опции ЛР №5: поворотная крышка 30° + скругление 0.75")]
        [TestCase(
            GrommetType.SwivelCover,
            180.0,
            12.0,
            35.0,
            5.0,
            2.5,
            TestName = "Опции ЛР №5: поворотная крышка 180° + скругление 2.5")]
        [TestCase(
            GrommetType.BrushEntry,
            90.0,
            7.5,
            15.0,
            1.5,
            0.75,
            TestName = "Опции ЛР №5: щёточный ввод b = d/2 = 7.5 + R = 0.75")]
        [TestCase(
            GrommetType.BrushEntry,
            90.0,
            25.0,
            50.0,
            5.0,
            2.5,
            TestName = "Опции ЛР №5: щёточный ввод b = 25 при d = 50 + R = 2.5")]
        public void Validate_ValidOptionalConfigurations_IsValid(
            GrommetType type,
            double sectorAngle,
            double brushSlotWidth,
            double cableHoleDiameter,
            double flangeThickness,
            double filletRadius)
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = 80.0,
                SeatDiameter = 70.0,
                CableHoleDiameter = cableHoleDiameter,
                TotalHeight = 20.0,
                FlangeThickness = flangeThickness,
                Type = type,
                SectorAngle = sectorAngle,
                BrushSlotWidth = brushSlotWidth,
                IsFilletEnabled = true,
                FlangeFilletRadius = filletRadius
            };

            Assert.That(parameters.IsValid, Is.True);
        }

        [TestCase(
            TestName = "ResetAll: восстанавливает дефолты, тип и скругление")]
        public void ResetAll_AfterInvalidInput_RestoresDefaultsAndValidState()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = null,
                SeatDiameter = 10.0,
                CableHoleDiameter = 90.0,
                TotalHeight = 5.0,
                FlangeThickness = 10.0,
                Type = GrommetType.BrushEntry,
                SectorAngle = 150.0,
                BrushSlotWidth = 20.0,
                IsFilletEnabled = true,
                FlangeFilletRadius = 2.0
            };

            Assert.That(parameters.IsValid, Is.False);

            parameters.ResetAll();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.Type, Is.EqualTo(GrommetType.Standard));
                Assert.That(parameters.IsFilletEnabled, Is.False);
                Assert.That(parameters.FlangeDiameter, Is.EqualTo(70.0));
                Assert.That(parameters.SeatDiameter, Is.EqualTo(60.0));
                Assert.That(parameters.CableHoleDiameter, Is.EqualTo(35.0));
                Assert.That(parameters.TotalHeight, Is.EqualTo(20.0));
                Assert.That(parameters.FlangeThickness, Is.EqualTo(2.5));
                Assert.That(parameters.SectorAngle, Is.EqualTo(90.0));
                Assert.That(parameters.BrushSlotWidth, Is.EqualTo(12.0));
                Assert.That(parameters.FlangeFilletRadius, Is.EqualTo(1.0));
                Assert.That(parameters.IsValid, Is.True);
                Assert.That(parameters.LastValidationResult.IsValid, Is.True);
            });
        }
    }
}
