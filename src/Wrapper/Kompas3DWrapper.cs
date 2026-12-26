namespace GrommetPlugin.Wrapper
{
    using System;
    using System.Runtime.InteropServices;
    using Kompas6API5;
    using Kompas6Constants3D;

    /// <summary>
    /// Класс-обёртка над COM API5 САПР КОМПАС-3D v24.
    /// </summary>
    public class Kompas3DWrapper
    {
        //TODO: XML-comments
        private const string KompasProgId = "KOMPAS.Application.5";
        private const short MainLineStyle = 1;
        private const double OffsetTolerance = 1e-9;
        private const double ThroughCutOvertravel = 1.0;

        private KompasObject _kompas;
        private ksDocument3D _document3D;
        private ksPart _part;
        private ksEntity _currentSketch;
        private ksSketchDefinition _currentSketchDefinition;
        private ksDocument2D _currentDocument2D;

        /// <summary>
        /// Подключается к запущенному КОМПАС-3D или открывает новый экземпляр.
        /// </summary>
        public void OpenCad()
        {
            if (TryReuseExistingConnection())
            {
                return;
            }

            try
            {
                _kompas = (KompasObject)Marshal.GetActiveObject(KompasProgId);
            }
            catch (COMException)
            {
                Type kompasType = Type.GetTypeFromProgID(KompasProgId);
                if (kompasType == null)
                {
                    throw new InvalidOperationException(
                        "КОМПАС-3D не установлен или COM-сервер " +
                        "KOMPAS.Application.5 не зарегистрирован в системе.");
                }

                _kompas = (KompasObject)Activator.CreateInstance(kompasType);
            }

            if (_kompas == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить COM-объект приложения КОМПАС-3D.");
            }

            _kompas.Visible = true;
            _kompas.ActivateControllerAPI();
        }

        /// <summary>
        /// Создаёт пустой видимый документ трёхмерной детали.
        /// </summary>
        public void CreateDocument3D()
        {
            EnsureConnected();
            ResetSketchState();

            _document3D = (ksDocument3D)_kompas.Document3D();
            if (_document3D == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить интерфейс 3D-документа КОМПАС-3D.");
            }

            bool isCreated = _document3D.Create(false, true);
            if (!isCreated)
            {
                throw new InvalidOperationException(
                    "Не удалось создать новый документ 3D-детали в КОМПАС-3D.");
            }

            _part = (ksPart)_document3D.GetPart((short)Part_Type.pTop_Part);
            if (_part == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить корневой компонент детали (pTop_Part).");
            }

            _part.name = "Заглушка для проводов";
            _part.Update();
        }

        /// <summary>
        /// Создаёт и открывает для редактирования эскиз на плоскости XOY
        /// или на смещённой относительно XOY плоскости по оси Z.
        /// </summary>
        /// <param name="offsetZ">Смещение плоскости эскиза вдоль оси Z, мм.</param>
        public void CreateSketch(double offsetZ)
        {
            EnsurePartCreated();
            if (_currentDocument2D != null)
            {
                throw new InvalidOperationException(
                    "Предыдущий эскиз не закрыт перед созданием нового.");
            }

            ksEntity targetPlane = GetTargetPlane(offsetZ);

            ksEntity sketch = (ksEntity)_part.NewEntity(
                (short)Obj3dType.o3d_sketch);
            if (sketch == null)
            {
                throw new InvalidOperationException(
                    "Не удалось создать сущность эскиза в детали.");
            }

            ksSketchDefinition sketchDef =
                (ksSketchDefinition)sketch.GetDefinition();
            if (sketchDef == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить параметры эскиза.");
            }

            sketchDef.SetPlane(targetPlane);
            if (!sketch.Create())
            {
                throw new InvalidOperationException(
                    "Не удалось зафиксировать эскиз в дереве построения.");
            }

            ksDocument2D document2D = (ksDocument2D)sketchDef.BeginEdit();
            if (document2D == null)
            {
                throw new InvalidOperationException(
                    "Не удалось открыть эскиз в режиме редактирования.");
            }

            _currentSketch = sketch;
            _currentSketchDefinition = sketchDef;
            _currentDocument2D = document2D;
        }

        /// <summary>
        /// Строит замкнутую окружность основной линией в активном эскизе.
        /// </summary>
        /// <param name="centerX">Координата X центра окружности, мм.</param>
        /// <param name="centerY">Координата Y центра окружности, мм.</param>
        /// <param name="radius">Радиус окружности, мм.</param>
        public void DrawCircle(
            double centerX,
            double centerY,
            double radius)
        {
            if (_currentDocument2D == null)
            {
                throw new InvalidOperationException(
                    "Эскиз не открыт для редактирования.");
            }

            if (radius <= 0.0 || double.IsNaN(radius) || double.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(radius),
                    "Радиус окружности должен быть положительным конечным числом.");
            }

            _currentDocument2D.ksCircle(centerX, centerY, radius, MainLineStyle);
        }

        /// <summary>
        /// Завершает редактирование активного эскиза и выполняет прямое
        /// твердотельное выдавливание на заданную глубину.
        /// </summary>
        /// <param name="depth">Глубина выдавливания в прямом направлении, мм.</param>
        /// <param name="isBase">
        /// Признак базовой операции (<c>true</c> — основание,
        /// <c>false</c> — приклеивание).
        /// </param>
        public void Extrude(double depth, bool isBase)
        {
            EnsurePartCreated();
            //TODO: duplication
            if (_currentSketch == null)
            {
                throw new InvalidOperationException(
                    "Отсутствует активный эскиз для операции выдавливания.");
            }

            if (depth <= 0.0 || double.IsNaN(depth) || double.IsInfinity(depth))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(depth),
                    "Глубина выдавливания должна быть положительным числом.");
            }

            try
            {
                FinishSketchEdit();

                if (isBase)
                {
                    CreateBaseExtrusion(depth);
                }
                else
                {
                    CreateBossExtrusion(depth);
                }
            }
            finally
            {
                _currentSketch = null;
            }
        }

        /// <summary>
        /// Завершает редактирование активного эскиза и вырезает его контур
        /// выдавливанием через тело детали.
        /// </summary>
        /// <param name="depth">Глубина вырезания, мм.</param>
        /// <param name="throughAll">
        /// Признак сквозного вырезания в обе стороны с запасом.
        /// </param>
        public void CutExtrude(double depth, bool throughAll = false)
        {
            EnsurePartCreated();
            if (_currentSketch == null)
            {
                throw new InvalidOperationException(
                    "Отсутствует активный эскиз для операции вырезания.");
            }

            if (depth <= 0.0 || double.IsNaN(depth) || double.IsInfinity(depth))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(depth),
                    "Глубина вырезания должна быть положительным числом.");
            }

            try
            {
                FinishSketchEdit();

                ksEntity cutEntity = (ksEntity)_part.NewEntity(
                    (short)Obj3dType.o3d_cutExtrusion);
                if (cutEntity == null)
                {
                    throw new InvalidOperationException(
                        "Не удалось создать сущность вырезания выдавливанием.");
                }

                ksCutExtrusionDefinition cutDef =
                    (ksCutExtrusionDefinition)cutEntity.GetDefinition();
                if (cutDef == null)
                {
                    throw new InvalidOperationException(
                        "Не удалось получить параметры операции вырезания.");
                }

                cutDef.cut = true;
                if (throughAll)
                {
                    double cutDepth = depth + ThroughCutOvertravel;
                    cutDef.directionType = (short)Direction_Type.dtBoth;
                    cutDef.SetSideParam(
                        true,
                        (short)End_Type.etBlind,
                        cutDepth,
                        0.0,
                        false);
                    cutDef.SetSideParam(
                        false,
                        (short)End_Type.etBlind,
                        cutDepth,
                        0.0,
                        false);
                }
                else
                {
                    cutDef.directionType = (short)Direction_Type.dtReverse;
                    cutDef.SetSideParam(
                        false,
                        (short)End_Type.etBlind,
                        depth,
                        0.0,
                        false);
                }

                cutDef.SetThinParam(false, 0, 0.0, 0.0);
                cutDef.SetSketch(_currentSketch);

                if (!cutEntity.Create())
                {
                    throw new InvalidOperationException(
                        "Операция вырезания выдавливанием завершилась ошибкой.");
                }
            }
            finally
            {
                _currentSketch = null;
            }
        }

        /// <summary>
        /// Обновляет корневой компонент и перестраивает активный 3D-документ.
        /// </summary>
        public void RebuildModel()
        {
            EnsurePartCreated();
            _part.Update();
            _document3D.RebuildDocument();
        }

        private bool TryReuseExistingConnection()
        {
            if (_kompas == null)
            {
                return false;
            }

            try
            {
                _kompas.Visible = true;
                _kompas.ActivateControllerAPI();
                return true;
            }
            catch (COMException)
            {
                ResetCadState();
                return false;
            }
            catch (InvalidComObjectException)
            {
                ResetCadState();
                return false;
            }
        }

        private ksEntity GetTargetPlane(double offsetZ)
        {
            ksEntity basePlane = (ksEntity)_part.GetDefaultEntity(
                (short)Obj3dType.o3d_planeXOY);
            if (basePlane == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить базовую плоскость XOY.");
            }

            if (Math.Abs(offsetZ) <= OffsetTolerance)
            {
                return basePlane;
            }

            ksEntity offsetPlane = (ksEntity)_part.NewEntity(
                (short)Obj3dType.o3d_planeOffset);
            //TODO: duplication
            if (offsetPlane == null)
            {
                throw new InvalidOperationException(
                    "Не удалось создать сущность смещённой плоскости.");
            }

            ksPlaneOffsetDefinition planeDef =
                (ksPlaneOffsetDefinition)offsetPlane.GetDefinition();
            //TODO: duplication
            if (planeDef == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить параметры смещённой плоскости.");
            }

            planeDef.SetPlane(basePlane);
            planeDef.direction = offsetZ > 0.0;
            planeDef.offset = Math.Abs(offsetZ);
            offsetPlane.hidden = true;

            if (!offsetPlane.Create())
            {
                throw new InvalidOperationException(
                    "Не удалось создать смещённую плоскость в модели.");
            }

            return offsetPlane;
        }

        //TODO: XML-comments
        private void CreateBaseExtrusion(double depth)
        {
            ksEntity extrusion = (ksEntity)_part.NewEntity(
                (short)Obj3dType.o3d_baseExtrusion);
            if (extrusion == null)
            {
                throw new InvalidOperationException(
                    "Не удалось создать сущность базового выдавливания.");
            }

            ksBaseExtrusionDefinition extrusionDef =
                (ksBaseExtrusionDefinition)extrusion.GetDefinition();
            if (extrusionDef == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить параметры базового выдавливания.");
            }

            extrusionDef.directionType = (short)Direction_Type.dtNormal;
            extrusionDef.SetSideParam(
                true,
                (short)End_Type.etBlind,
                depth,
                0.0,
                false);
            extrusionDef.SetThinParam(false, 0, 0.0, 0.0);
            extrusionDef.SetSketch(_currentSketch);

            if (!extrusion.Create())
            {
                throw new InvalidOperationException(
                    "Базовая операция выдавливания завершилась ошибкой.");
            }
        }

        private void CreateBossExtrusion(double depth)
        {
            ksEntity extrusion = (ksEntity)_part.NewEntity(
                (short)Obj3dType.o3d_bossExtrusion);
            //TODO: duplication
            if (extrusion == null)
            {
                throw new InvalidOperationException(
                    "Не удалось создать сущность приклеивания выдавливанием.");
            }

            ksBossExtrusionDefinition extrusionDef =
                (ksBossExtrusionDefinition)extrusion.GetDefinition();
            //TODO: duplication
            if (extrusionDef == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить параметры приклеивания выдавливанием.");
            }

            extrusionDef.directionType = (short)Direction_Type.dtNormal;
            extrusionDef.SetSideParam(
                true,
                (short)End_Type.etBlind,
                depth,
                0.0,
                false);
            extrusionDef.SetThinParam(false, 0, 0.0, 0.0);
            extrusionDef.SetSketch(_currentSketch);

            if (!extrusion.Create())
            {
                throw new InvalidOperationException(
                    "Операция приклеивания выдавливанием завершилась ошибкой.");
            }
        }

        private void FinishSketchEdit()
        {
            try
            {
                _currentSketchDefinition?.EndEdit();
            }
            finally
            {
                _currentSketchDefinition = null;
                _currentDocument2D = null;
            }
        }

        private void ResetSketchState()
        {
            _currentSketch = null;
            _currentSketchDefinition = null;
            _currentDocument2D = null;
        }

        private void ResetCadState()
        {
            ResetSketchState();
            _part = null;
            _document3D = null;
            _kompas = null;
        }

        private void EnsureConnected()
        {
            if (_kompas == null)
            {
                throw new InvalidOperationException(
                    "Нет подключения к КОМПАС-3D.");
            }
        }

        private void EnsurePartCreated()
        {
            if (_part == null || _document3D == null)
            {
                throw new InvalidOperationException(
                    "Документ детали не создан.");
            }
        }
    }
}
