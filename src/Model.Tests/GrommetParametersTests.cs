namespace GrommetPlugin.Model.Tests
{
    using NUnit.Framework;

    //TODO: В модульных тестах не надо ставить XML комментарии, т.к. его части отдельно не вызываются, комментарии ставятся только к общим вызываемым частям (константам, например). Для самих тестов достаточно TestName.
    /// <summary>
    /// Модульные тесты класса <see cref="GrommetParameters"/>.
    /// </summary>
    [TestFixture]
    public class GrommetParametersTests
    {
        /// <summary>
        /// Проверяет значения по умолчанию и валидность начальной конфигурации.
        /// </summary>
        [Test]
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
                Assert.That(parameters.Validate().IsValid, Is.True);
            });
        }

        /// <summary>
        /// Проверяет доступ к каждому параметру через метод
        /// <see cref="GrommetParameters.GetParameter"/>.
        /// </summary>
        /// <param name="type">Тип параметра.</param>
        /// <param name="expectedMin">Нижняя граница по ТЗ.</param>
        /// <param name="expectedMax">Верхняя граница по ТЗ.</param>
        [TestCase(ParameterType.FlangeDiameter, 50.0, 100.0)]
        [TestCase(ParameterType.SeatDiameter, 40.0, 90.0)]
        [TestCase(ParameterType.CableHoleDiameter, 15.0, 60.0)]
        [TestCase(ParameterType.TotalHeight, 12.0, 35.0)]
        [TestCase(ParameterType.FlangeThickness, 1.5, 5.0)]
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

        /// <summary>
        /// Проверяет динамический пересчёт всех границ для стандартных,
        /// граничных, конфликтных и невалидных значений.
        /// </summary>
        [Test]
        public void DynamicBounds_StandardClampedAndNullValues_ComputeExpectedLimits()
        {
            var parameters = new GrommetParameters();

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(68.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(45.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(62.0));
                Assert.That(parameters.MaxCableHoleDiameter, Is.EqualTo(50.0));
            });

            parameters.FlangeDiameter = null;
            parameters.SeatDiameter = double.NaN;
            parameters.CableHoleDiameter = double.PositiveInfinity;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(40.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(parameters.MaxCableHoleDiameter, Is.EqualTo(60.0));
            });

            parameters.FlangeDiameter = 50.0;
            parameters.SeatDiameter = 40.0;
            parameters.CableHoleDiameter = 40.0;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(50.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(42.0));
                Assert.That(parameters.MaxCableHoleDiameter, Is.EqualTo(30.0));
            });

            parameters.FlangeDiameter = 120.0;
            parameters.SeatDiameter = 95.0;
            parameters.CableHoleDiameter = 85.0;

            Assert.Multiple(() =>
            {
                Assert.That(parameters.MinFlangeDiameter, Is.EqualTo(100.0));
                Assert.That(parameters.MinSeatDiameter, Is.EqualTo(90.0));
                Assert.That(parameters.MaxSeatDiameter, Is.EqualTo(90.0));
                Assert.That(parameters.MaxCableHoleDiameter, Is.EqualTo(60.0));
            });
        }

        /// <summary>
        /// Проверяет фиксацию ошибок типа 1 при пустом, NaN и бесконечном значении.
        /// </summary>
        /// <param name="invalidValue">Невалидное значение.</param>
        [TestCase(null)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Validate_MissingOrNonFiniteValues_ReportsType1OnlyForAffectedParam(
            double? invalidValue)
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = invalidValue,
                TotalHeight = invalidValue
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

        /// <summary>
        /// Проверяет ошибки типа 2 (выход за пределы) для всех пяти параметров.
        /// </summary>
        /// <param name="type">Тестируемый параметр.</param>
        /// <param name="value">Значение вне диапазона ТЗ.</param>
        [TestCase(ParameterType.FlangeDiameter, 49.9)]
        [TestCase(ParameterType.FlangeDiameter, 100.1)]
        [TestCase(ParameterType.SeatDiameter, 39.9)]
        [TestCase(ParameterType.SeatDiameter, 90.1)]
        [TestCase(ParameterType.CableHoleDiameter, 14.9)]
        [TestCase(ParameterType.CableHoleDiameter, 60.1)]
        [TestCase(ParameterType.TotalHeight, 11.9)]
        [TestCase(ParameterType.TotalHeight, 35.1)]
        [TestCase(ParameterType.FlangeThickness, 1.4)]
        [TestCase(ParameterType.FlangeThickness, 5.1)]
        public void Validate_OutOfRangeParameter_ReportsType2Error(
            ParameterType type,
            double value)
        {
            var parameters = new GrommetParameters();
            parameters.GetParameter(type).Value = value;

            ValidationResult result = parameters.Validate();

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.HasErrorFor(type), Is.True);
                Assert.That(
                    result.GetMessagesByType(ValidationErrorType.OutOfRange).Count,
                    Is.EqualTo(1));
            });
        }

        /// <summary>
        /// Проверяет все три зависимости (ошибки типа 3) и подсветку обеих сторон.
        /// </summary>
        [Test]
        public void Validate_DependencyViolations_ReportsAllThreeRulesAndBothParams()
        {
            var parameters = new GrommetParameters
            {
                FlangeDiameter = 70.0,
                SeatDiameter = 63.0,
                CableHoleDiameter = 54.0,
                TotalHeight = 12.0,
                FlangeThickness = 12.0
            };

            ValidationResult result = parameters.Validate();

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

        /// <summary>
        /// Проверяет одновременное отображение ошибок всех трёх типов
        /// (сценарий рисунка 3.3 Проекта системы).
        /// </summary>
        [Test]
        public void Validate_CombinedThreeErrorTypes_MatchesSystemDesignExample()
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
                    result.GetMessagesByType(ValidationErrorType.OutOfRange).Count,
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

        /// <summary>
        /// Проверяет отсутствие ложных отказов IEEE 754 на точных дробных
        /// границах и во всех крайних валидных конфигурациях ТЗ.
        /// </summary>
        /// <param name="d1">Внешний диаметр фланца D1, мм.</param>
        /// <param name="d2">Посадочный диаметр цилиндра D2, мм.</param>
        /// <param name="d">Диаметр отверстия под кабели d, мм.</param>
        /// <param name="height">Общая высота H, мм.</param>
        /// <param name="thickness">Толщина бортика h, мм.</param>
        [TestCase(50.0, 40.0, 15.0, 12.0, 1.5)]
        [TestCase(50.0, 42.0, 32.0, 12.0, 5.0)]
        [TestCase(100.0, 90.0, 60.0, 35.0, 5.0)]
        [TestCase(100.0, 40.0, 15.0, 35.0, 1.5)]
        [TestCase(78.0, 70.0, 60.0, 12.0, 5.0)]
        [TestCase(64.1, 56.1, 46.1, 20.0, 2.5)]
        [TestCase(64.6, 56.6, 46.6, 20.0, 2.5)]
        [TestCase(64.02, 56.02, 46.02, 20.0, 2.5)]
        [TestCase(50.3, 40.3, 30.3, 20.0, 2.5)]
        [TestCase(74.1, 64.1, 54.1, 20.0, 2.5)]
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

        /// <summary>
        /// Проверяет сброс всех параметров к значениям по умолчанию
        /// методом <see cref="GrommetParameters.ResetAll"/>.
        /// </summary>
        [Test]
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
            });
        }

        /// <summary>
        /// Проверяет, что пропуск каждого из пяти параметров по отдельности
        /// фиксируется как ошибка типа 1 и не вызывает ошибок зависимостей.
        /// </summary>
        /// <param name="parameterType">Тип пропущенного параметра.</param>
        [TestCase(ParameterType.FlangeDiameter)]
        [TestCase(ParameterType.SeatDiameter)]
        [TestCase(ParameterType.CableHoleDiameter)]
        [TestCase(ParameterType.TotalHeight)]
        [TestCase(ParameterType.FlangeThickness)]
        public void Validate_SingleMissingParameter_SkipsRelatedDependencyChecks(
            ParameterType parameterType)
        {
            var parameters = new GrommetParameters();
            parameters.GetParameter(parameterType).Value = null;

            ValidationResult result = parameters.Validate();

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
    }
}
