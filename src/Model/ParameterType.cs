namespace GrommetPlugin.Model
{
    /// <summary>
    /// Типы изменяемых геометрических параметров заглушки.
    /// </summary>
    public enum ParameterType
    {
        /// <summary>
        /// Внешний диаметр опорного фланца D1.
        /// </summary>
        FlangeDiameter,

        /// <summary>
        /// Диаметр посадочного цилиндра D2.
        /// </summary>
        SeatDiameter,

        /// <summary>
        /// Диаметр отверстия под кабели d.
        /// </summary>
        CableHoleDiameter,

        /// <summary>
        /// Общая высота посадки изделия H.
        /// </summary>
        TotalHeight,

        /// <summary>
        /// Толщина опорного буртика фланца h.
        /// </summary>
        FlangeThickness,

        /// <summary>
        /// Угол секторного выреза поворотной крышки α.
        /// </summary>
        SectorAngle,

        /// <summary>
        /// Ширина прямоугольного паза щёточного ввода b.
        /// </summary>
        BrushSlotWidth,

        /// <summary>
        /// Радиус скругления наружной кромки фланца R.
        /// </summary>
        FlangeFilletRadius
    }
}
