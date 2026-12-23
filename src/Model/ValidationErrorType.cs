namespace GrommetPlugin.Model
{
    /// <summary>
    /// Типы (уровни) ошибок валидации параметров заглушки.
    /// </summary>
    public enum ValidationErrorType
    {
        /// <summary>
        /// Ошибка типа 1: пустое поле или нечисловой ввод.
        /// </summary>
        EmptyOrInvalidFormat,

        /// <summary>
        /// Ошибка типа 2: выход за технологические границы из ТЗ.
        /// </summary>
        OutOfRange,

        /// <summary>
        /// Ошибка типа 3: нарушение взаимной геометрической зависимости.
        /// </summary>
        DependencyViolation
    }
}
