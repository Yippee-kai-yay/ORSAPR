namespace GrommetPlugin.Wrapper
{
    using System;
    using GrommetPlugin.Model;

    /// <summary>
    /// Строитель трёхмерной модели заглушки для проводов в столешнице.
    /// </summary>
    public class GrommetBuilder
    {
        /// <summary>
        /// Толщина стенки полого посадочного цилиндра, мм.
        /// </summary>
        private const double CylinderWallThickness = 2.5;

        /// <summary>
        /// Минимальный зазор между отверстием под кабели и стенкой, мм.
        /// </summary>
        private const double HoleWallClearance = 2.5;

        /// <summary>
        /// Объект низкоуровневого взаимодействия с COM API КОМПАС-3D.
        /// </summary>
        private readonly Kompas3DWrapper _wrapper;

        /// <summary>
        /// Инициализирует строитель и создаёт экземпляр обёртки КОМПАС-3D.
        /// </summary>
        public GrommetBuilder()
        {
            _wrapper = new Kompas3DWrapper();
        }

        /// <summary>
        /// Проверяет параметры и выполняет пошаговое построение заглушки.
        /// </summary>
        /// <param name="parameters">
        /// Проверенный набор геометрических параметров.
        /// </param>
        public void Build(GrommetParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            if (!parameters.IsValid)
            {
                throw new ArgumentException(
                    "Невозможно построить модель: параметры с ошибками.",
                    nameof(parameters));
            }

            _wrapper.OpenCad();
            _wrapper.CreateDocument3D();

            BuildFlange(
                parameters.FlangeDiameter.Value,
                parameters.FlangeThickness.Value);
            BuildSeatCylinder(
                parameters.SeatDiameter.Value,
                parameters.FlangeThickness.Value,
                parameters.TotalHeight.Value);
            CutCableOpening(parameters);

            if (parameters.IsFilletEnabled)
            {
                ApplyFlangeFillet(
                    parameters.FlangeDiameter.Value,
                    parameters.FlangeFilletRadius.Value);
            }

            _wrapper.RebuildModel();
        }

        /// <summary>
        /// Закрывает последний созданный документ детали в КОМПАС-3D.
        /// </summary>
        public void CloseActiveDocument()
        {
            _wrapper.CloseDocument();
        }

        /// <summary>
        /// Строит опорный фланец заглушки на базовой плоскости XOY.
        /// </summary>
        /// <param name="flangeDiameter">
        /// Внешний диаметр фланца D1, мм.
        /// </param>
        /// <param name="flangeThickness">Толщина бортика h, мм.</param>
        private void BuildFlange(
            double flangeDiameter,
            double flangeThickness)
        {
            _wrapper.CreateSketch(0.0);
            _wrapper.DrawCircle(0.0, 0.0, flangeDiameter / 2.0);
            _wrapper.Extrude(flangeThickness, true);
        }

        /// <summary>
        /// Строит полый посадочный цилиндр на смещённой плоскости Z = h.
        /// </summary>
        /// <param name="seatDiameter">Посадочный диаметр D2, мм.</param>
        /// <param name="flangeThickness">Толщина бортика h, мм.</param>
        /// <param name="totalHeight">Общая высота посадки H, мм.</param>
        private void BuildSeatCylinder(
            double seatDiameter,
            double flangeThickness,
            double totalHeight)
        {
            double outerRadius = seatDiameter / 2.0;
            double innerRadius = outerRadius - CylinderWallThickness;
            double skirtHeight = totalHeight - flangeThickness;

            _wrapper.CreateSketch(flangeThickness);
            _wrapper.DrawCircle(0.0, 0.0, outerRadius);
            _wrapper.DrawCircle(0.0, 0.0, innerRadius);
            _wrapper.Extrude(skirtHeight, false);
        }

        /// <summary>
        /// Вырезает кабельный проём согласно выбранному типу заглушки.
        /// </summary>
        /// <param name="parameters">Параметры строящейся заглушки.</param>
        private void CutCableOpening(GrommetParameters parameters)
        {
            switch (parameters.Type)
            {
                case GrommetType.SwivelCover:
                    CutSwivelSector(
                        parameters.CableHoleDiameter.Value,
                        parameters.SectorAngle.Value,
                        parameters.TotalHeight.Value);
                    break;
                case GrommetType.BrushEntry:
                    CutBrushSlot(
                        parameters.CableHoleDiameter.Value,
                        parameters.BrushSlotWidth.Value,
                        parameters.TotalHeight.Value);
                    break;
                default:
                    CutStandardCableHole(
                        parameters.SeatDiameter.Value,
                        parameters.CableHoleDiameter.Value,
                        parameters.TotalHeight.Value);
                    break;
            }
        }

        /// <summary>
        /// Вырезает смещённое круглое отверстие монолитной заглушки.
        /// </summary>
        /// <param name="seatDiameter">Посадочный диаметр D2, мм.</param>
        /// <param name="cableHoleDiameter">
        /// Диаметр выреза под кабели d, мм.
        /// </param>
        /// <param name="totalHeight">Общая высота посадки H, мм.</param>
        private void CutStandardCableHole(
            double seatDiameter,
            double cableHoleDiameter,
            double totalHeight)
        {
            double outerRadius = seatDiameter / 2.0;
            double innerRadius = outerRadius - CylinderWallThickness;
            double holeRadius = cableHoleDiameter / 2.0;
            double offsetX = Math.Max(
                0.0,
                innerRadius - holeRadius - HoleWallClearance);

            _wrapper.CreateSketch(0.0);
            _wrapper.DrawCircle(offsetX, 0.0, holeRadius);
            _wrapper.CutExtrude(totalHeight, true);
        }

        /// <summary>
        /// Вырезает секторное окно поворотной крышки.
        /// </summary>
        /// <param name="cableHoleDiameter">
        /// Диаметр зоны кабельного окна d, мм.
        /// </param>
        /// <param name="sectorAngle">Угол раскрытия сектора α, град.</param>
        /// <param name="totalHeight">Общая высота посадки H, мм.</param>
        private void CutSwivelSector(
            double cableHoleDiameter,
            double sectorAngle,
            double totalHeight)
        {
            _wrapper.CreateSketch(0.0);
            _wrapper.DrawSector(
                0.0,
                0.0,
                cableHoleDiameter / 2.0,
                sectorAngle);
            _wrapper.CutExtrude(totalHeight, true);
        }

        /// <summary>
        /// Вырезает прямоугольный паз под щёточный ввод.
        /// </summary>
        /// <param name="cableHoleDiameter">
        /// Диаметр описанной зоны кабельного окна d, мм.
        /// </param>
        /// <param name="brushSlotWidth">Ширина паза b, мм.</param>
        /// <param name="totalHeight">Общая высота посадки H, мм.</param>
        private void CutBrushSlot(
            double cableHoleDiameter,
            double brushSlotWidth,
            double totalHeight)
        {
            double dSquared = cableHoleDiameter * cableHoleDiameter;
            double bSquared = brushSlotWidth * brushSlotWidth;
            double slotLength = Math.Sqrt(dSquared - bSquared);

            _wrapper.CreateSketch(0.0);
            _wrapper.DrawRectangle(0.0, 0.0, slotLength, brushSlotWidth);
            _wrapper.CutExtrude(totalHeight, true);
        }

        /// <summary>
        /// Скругляет верхнюю наружную кромку опорного фланца в плоскости Z=0.
        /// </summary>
        /// <param name="flangeDiameter">Внешний диаметр фланца D1, мм.</param>
        /// <param name="filletRadius">Радиус скругления R, мм.</param>
        private void ApplyFlangeFillet(
            double flangeDiameter,
            double filletRadius)
        {
            _wrapper.ApplyFillet(
                flangeDiameter / 2.0,
                0.0,
                0.0,
                filletRadius);
        }
    }
}
