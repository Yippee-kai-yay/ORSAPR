namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public class GrommetParametersTests
    {
        [TestCase(
            TestName = "Конструктор: значения по умолчанию валидны")]
        public void Constructor_SetsDefaultValuesAndIsValid()
        {
            var parameters = new GrommetParameters();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.FlangeDiameter, Is.EqualTo(70.0));
                Assert.That(parameters.SeatDiameter, Is.EqualTo(60.0));
                Assert.That(parameters.CableHoleDiameter, Is.EqualTo(35.0));
                Assert.That(parameters.TotalHeight, Is.EqualTo(20.0));
                Assert.That(parameters.FlangeThickness, Is.EqualTo(2.5));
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
            TestName = "Динамические границы: норма, null и Clamp")]
        public void DynamicBounds_StandardClampedAndNull_ComputeExpected()
        {
            var parameters = new GrommetParameters();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(68.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(45.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(62.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(50.0));
            });

            parameters.FlangeDiameter = null;
            parameters.SeatDiameter = null;
            parameters.CableHoleDiameter = null;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(40.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(60.0));
            });

            parameters.FlangeDiameter = 50.0;
            parameters.SeatDiameter = 40.0;
            parameters.CableHoleDiameter = 40.0;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(42.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(30.0));
            });

            parameters.FlangeDiameter = 120.0;
            parameters.SeatDiameter = 95.0;
            parameters.CableHoleDiameter = 85.0;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(100.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(90.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(
                    parameters.MaxCableHoleDiameter,
                    Is.EqualTo(60.0));
            });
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
            TestName = "Нарушение всех трёх зависимостей (ошибки типа 3)")]
        public void Validate_DependencyViolations_ReportsAllThreeRules()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = 70.0,
                SeatDiameter = 63.0,
                CableHoleDiameter = 54.0,
                TotalHeight = 12.0,
                FlangeThickness = 12.0
            };

            ValidationResult result = parameters.LastValidationResult;

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation).Count,
                    Is.EqualTo(3));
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
            TestName = "ResetAll: восстанавливает дефолты и валидность")]
        public void ResetAll_AfterInvalidInput_RestoresDefaultsAndValidState()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = null,
                SeatDiameter = 10.0,
                CableHoleDiameter = 90.0,
                TotalHeight = 5.0,
                FlangeThickness = 10.0
            };

            Assert.That(parameters.IsValid, Is.False);

            parameters.ResetAll();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.FlangeDiameter, Is.EqualTo(70.0));
                Assert.That(parameters.SeatDiameter, Is.EqualTo(60.0));
                Assert.That(parameters.CableHoleDiameter, Is.EqualTo(35.0));
                Assert.That(parameters.TotalHeight, Is.EqualTo(20.0));
                Assert.That(parameters.FlangeThickness, Is.EqualTo(2.5));
                Assert.That(parameters.IsValid, Is.True);
                Assert.That(parameters.LastValidationResult.IsValid, Is.True);
            });
        }
    }
}
