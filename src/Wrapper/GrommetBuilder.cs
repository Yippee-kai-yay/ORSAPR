namespace GrommetPlugin.Wrapper
{
    using System;
    using GrommetPlugin.Model;

    /// <summary>
    /// Строитель трёхмерной модели заглушки для проводов в столешнице.
    /// </summary>
    public class GrommetBuilder
    {
        //TODO: XML-comments
        private const double CylinderWallThickness = 2.5;
        private const double HoleWallClearance = 2.5;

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
        /// //TODO: RSDN
        /// <param name="parameters">Проверенный набор геометрических параметров.</param>
        public void Build(GrommetParameters parameters)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            if (!parameters.IsValid)
            {
                throw new ArgumentException(
                    "Невозможно построить модель: параметры содержат ошибки.",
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
            CutCableHole(
                parameters.SeatDiameter.Value,
                parameters.CableHoleDiameter.Value,
                parameters.TotalHeight.Value);

            _wrapper.RebuildModel();
        }

        //TODO: XML-comments
        private void BuildFlange(double flangeDiameter, double flangeThickness)
        {
            _wrapper.CreateSketch(0.0);
            _wrapper.DrawCircle(0.0, 0.0, flangeDiameter / 2.0);
            _wrapper.Extrude(flangeThickness, true);
        }

        //TODO: XML-comments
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


        private void CutCableHole(
            double seatDiameter,
            double cableHoleDiameter,
            double totalHeight)
        {
            double innerRadius = (seatDiameter / 2.0) - CylinderWallThickness;
            double holeRadius = cableHoleDiameter / 2.0;
            double offsetX = Math.Max(
                0.0,
                innerRadius - holeRadius - HoleWallClearance);

            _wrapper.CreateSketch(0.0);
            _wrapper.DrawCircle(offsetX, 0.0, holeRadius);
            _wrapper.CutExtrude(totalHeight, true);
        }
    }
}
