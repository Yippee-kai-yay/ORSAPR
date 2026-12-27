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
        /// <summary>
        /// Идентификатор COM-сервера КОМПАС-3D (API5).
        /// </summary>
        private const string KompasProgId = "KOMPAS.Application.5";

        /// <summary>
        /// Стиль основной линии эскиза в КОМПАС-3D.
        /// </summary>
        private const short MainLineStyle = 1;

        /// <summary>
        /// Допуск определения нулевого смещения и граничных углов.
        /// </summary>
        private const double OffsetTolerance = 1e-9;

        /// <summary>
        /// Запас глубины при двустороннем сквозном вырезании, мм.
        /// </summary>
        private const double ThroughCutOvertravel = 1.0;

        /// <summary>
        /// Коэффициент перевода градусов в радианы.
        /// </summary>
        private const double DegreesToRadians = Math.PI / 180.0;

        /// <summary>
        /// Ссылка на активную сессию приложения КОМПАС-3D.
        /// </summary>
        private KompasObject _kompas;

        /// <summary>
        /// Интерфейс текущего трёхмерного документа детали.
        /// </summary>
        private ksDocument3D _document3D;

        /// <summary>
        /// Интерфейс корневого компонента дерева построения.
        /// </summary>
        private ksPart _part;

        /// <summary>
        /// Интерфейс активного объекта эскиза.
        /// </summary>
        private ksEntity _currentSketch;

        /// <summary>
        /// Интерфейс определения активного эскиза.
        /// </summary>
        private ksSketchDefinition _currentSketchDefinition;

        /// <summary>
        /// Интерфейс графического редактирования активного эскиза.
        /// </summary>
        private ksDocument2D _currentDocument2D;

        /// <summary>
        /// Подключается к запущенному КОМПАС-3D или открывает новый процесс.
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
                        "KOMPAS.Application.5 не зарегистрирован.");
                }

                _kompas = (KompasObject)Activator.CreateInstance(kompasType);
            }

            if (_kompas == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить COM-объект КОМПАС-3D.");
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
                    "Не удалось создать новый документ детали в КОМПАС-3D.");
            }

            _part = (ksPart)_document3D.GetPart((short)Part_Type.pTop_Part);
            if (_part == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить корневой компонент (pTop_Part).");
            }

            _part.name = "Заглушка для проводов";
            _part.Update();
        }

        /// <summary>
        /// Закрывает активный 3D-документ (используется при стресс-тесте).
        /// </summary>
        public void CloseDocument()
        {
            if (_document3D == null)
            {
                return;
            }

            try
            {
                _document3D.close();
            }
            catch (COMException)
            {
                ResetCadState();
                return;
            }

            ResetSketchState();
            _part = null;
            _document3D = null;
        }

        /// <summary>
        /// Создаёт и открывает эскиз на плоскости XOY или смещённой по Z.
        /// </summary>
        /// <param name="offsetZ">
        /// Смещение плоскости эскиза вдоль оси Z, мм.
        /// </param>
        public void CreateSketch(double offsetZ)
        {
            EnsurePartCreated();
            if (_currentDocument2D != null)
            {
                throw new InvalidOperationException(
                    "Предыдущий эскиз не закрыт перед созданием нового.");
            }

            ksEntity targetPlane = GetTargetPlane(offsetZ);
            ksEntity sketch = CreateEntity(Obj3dType.o3d_sketch, "эскиз");
            ksSketchDefinition sketchDef =
                GetDefinition<ksSketchDefinition>(sketch, "эскиз");

            sketchDef.SetPlane(targetPlane);
            CommitEntity(sketch, "создание эскиза");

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
            EnsureSketchOpened();
            EnsurePositiveFinite(
                radius,
                nameof(radius),
                "Радиус окружности");

            _currentDocument2D.ksCircle(
                centerX,
                centerY,
                radius,
                MainLineStyle);
        }

        /// <summary>
        /// Строит отрезок основной линией в активном эскизе.
        /// </summary>
        /// <param name="x1">Координата X начальной точки, мм.</param>
        /// <param name="y1">Координата Y начальной точки, мм.</param>
        /// <param name="x2">Координата X конечной точки, мм.</param>
        /// <param name="y2">Координата Y конечной точки, мм.</param>
        public void DrawLine(double x1, double y1, double x2, double y2)
        {
            EnsureSketchOpened();
            _currentDocument2D.ksLineSeg(x1, y1, x2, y2, MainLineStyle);
        }

        /// <summary>
        /// Строит дугу окружности по углам основной линией в эскизе.
        /// </summary>
        /// <param name="centerX">Координата X центра дуги, мм.</param>
        /// <param name="centerY">Координата Y центра дуги, мм.</param>
        /// <param name="radius">Радиус дуги, мм.</param>
        /// <param name="startAngleDegrees">Начальный угол, град.</param>
        /// <param name="endAngleDegrees">Конечный угол, град.</param>
        /// <param name="direction">
        /// Направление отрисовки: 1 — против часовой, -1 — по часовой.
        /// </param>
        public void DrawArc(
            double centerX,
            double centerY,
            double radius,
            double startAngleDegrees,
            double endAngleDegrees,
            short direction = 1)
        {
            EnsureSketchOpened();
            EnsurePositiveFinite(radius, nameof(radius), "Радиус дуги");

            _currentDocument2D.ksArcByAngle(
                centerX,
                centerY,
                radius,
                startAngleDegrees,
                endAngleDegrees,
                direction,
                MainLineStyle);
        }

        /// <summary>
        /// Строит замкнутый прямоугольный контур по центру и габаритам.
        /// </summary>
        /// <param name="centerX">Координата X центра, мм.</param>
        /// <param name="centerY">Координата Y центра, мм.</param>
        /// <param name="width">Ширина прямоугольника по оси X, мм.</param>
        /// <param name="height">Высота прямоугольника по оси Y, мм.</param>
        public void DrawRectangle(
            double centerX,
            double centerY,
            double width,
            double height)
        {
            EnsureSketchOpened();
            EnsurePositiveFinite(
                width,
                nameof(width),
                "Ширина прямоугольника");
            EnsurePositiveFinite(
                height,
                nameof(height),
                "Высота прямоугольника");

            double halfWidth = width / 2.0;
            double halfHeight = height / 2.0;
            double left = centerX - halfWidth;
            double right = centerX + halfWidth;
            double bottom = centerY - halfHeight;
            double top = centerY + halfHeight;

            DrawLine(left, bottom, right, bottom);
            DrawLine(right, bottom, right, top);
            DrawLine(right, top, left, top);
            DrawLine(left, top, left, bottom);
        }

        /// <summary>
        /// Строит замкнутый круговой сектор в активном эскизе.
        /// </summary>
        /// <param name="centerX">Координата X вершины сектора, мм.</param>
        /// <param name="centerY">Координата Y вершины сектора, мм.</param>
        /// <param name="radius">Радиус дуги сектора, мм.</param>
        /// <param name="angleDegrees">Угол раскрытия сектора, град.</param>
        public void DrawSector(
            double centerX,
            double centerY,
            double radius,
            double angleDegrees)
        {
            EnsureSketchOpened();
            EnsurePositiveFinite(radius, nameof(radius), "Радиус сектора");

            if (angleDegrees <= 0.0
                || angleDegrees >= 360.0
                || double.IsNaN(angleDegrees)
                || double.IsInfinity(angleDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(angleDegrees),
                    "Угол сектора должен быть в интервале (0; 360) град.");
            }

            double halfAngle = angleDegrees / 2.0;
            double startAngle = 90.0 - halfAngle;
            double endAngle = 90.0 + halfAngle;
            bool isSemicircle =
                Math.Abs(angleDegrees - 180.0) <= OffsetTolerance;

            double startRad = startAngle * DegreesToRadians;
            double endRad = endAngle * DegreesToRadians;
            double startX = centerX + (radius * Math.Cos(startRad));
            double startY = isSemicircle
                ? centerY
                : centerY + (radius * Math.Sin(startRad));
            double endX = centerX + (radius * Math.Cos(endRad));
            double endY = isSemicircle
                ? centerY
                : centerY + (radius * Math.Sin(endRad));

            DrawArc(centerX, centerY, radius, startAngle, endAngle, 1);

            if (isSemicircle)
            {
                DrawLine(endX, endY, startX, startY);
            }
            else
            {
                DrawLine(centerX, centerY, startX, startY);
                DrawLine(endX, endY, centerX, centerY);
            }
        }

        /// <summary>
        /// Завершает активный эскиз и выполняет твердотельное выдавливание.
        /// </summary>
        /// <param name="depth">
        /// Глубина выдавливания в прямом направлении, мм.
        /// </param>
        /// <param name="isBase">
        /// Признак базовой операции (<c>true</c> — основание,
        /// <c>false</c> — приклеивание).
        /// </param>
        public void Extrude(double depth, bool isBase)
        {
            EnsurePartCreated();
            EnsureActiveSketch("выдавливание");
            EnsurePositiveFinite(
                depth,
                nameof(depth),
                "Глубина выдавливания");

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
        /// Завершает активный эскиз и вырезает его контур через деталь.
        /// </summary>
        /// <param name="depth">Глубина вырезания, мм.</param>
        /// <param name="throughAll">
        /// Признак сквозного вырезания в обе стороны с запасом.
        /// </param>
        public void CutExtrude(double depth, bool throughAll = false)
        {
            EnsurePartCreated();
            EnsureActiveSketch("вырезание");
            EnsurePositiveFinite(
                depth,
                nameof(depth),
                "Глубина вырезания");

            try
            {
                FinishSketchEdit();

                ksEntity cutEntity = CreateEntity(
                    Obj3dType.o3d_cutExtrusion,
                    "вырезание выдавливанием");
                ksCutExtrusionDefinition cutDef =
                    GetDefinition<ksCutExtrusionDefinition>(
                        cutEntity,
                        "вырезание выдавливанием");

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

                CommitEntity(cutEntity, "вырезание выдавливанием");
            }
            finally
            {
                _currentSketch = null;
            }
        }

        /// <summary>
        /// Выполняет скругление ребра, проходящего через заданную точку.
        /// </summary>
        /// <param name="pointX">Координата X точки на ребре, мм.</param>
        /// <param name="pointY">Координата Y точки на ребре, мм.</param>
        /// <param name="pointZ">Координата Z точки на ребре, мм.</param>
        /// <param name="radius">Радиус скругления, мм.</param>
        public void ApplyFillet(
            double pointX,
            double pointY,
            double pointZ,
            double radius)
        {
            EnsurePartCreated();
            EnsurePositiveFinite(
                radius,
                nameof(radius),
                "Радиус скругления");

            ksEntityCollection edges =
                (ksEntityCollection)_part.EntityCollection(
                    (short)Obj3dType.o3d_edge);
            if (edges == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить коллекцию рёбер модели.");
            }

            edges.SelectByPoint(pointX, pointY, pointZ);
            ksEntity targetEdge = (ksEntity)edges.First();
            if (targetEdge == null)
            {
                throw new InvalidOperationException(
                    "Не удалось найти кромку фланца для скругления.");
            }

            ksEntity fillet = CreateEntity(
                Obj3dType.o3d_fillet,
                "скругление");
            ksFilletDefinition filletDef =
                GetDefinition<ksFilletDefinition>(fillet, "скругление");

            filletDef.radius = radius;
            filletDef.tangent = false;

            ksEntityCollection filletEdges =
                (ksEntityCollection)filletDef.array();
            if (filletEdges == null)
            {
                throw new InvalidOperationException(
                    "Не удалось получить массив рёбер скругления.");
            }

            filletEdges.Clear();
            filletEdges.Add(targetEdge);

            CommitEntity(fillet, "скругление кромки");
        }

        /// <summary>
        /// Обновляет корневой компонент и перестраивает 3D-документ.
        /// </summary>
        public void RebuildModel()
        {
            EnsurePartCreated();
            _part.Update();
            _document3D.RebuildDocument();
        }

        /// <summary>
        /// Проверяет, что размер является положительным конечным числом.
        /// </summary>
        /// <param name="value">Проверяемое число.</param>
        /// <param name="parameterName">Имя аргумента для исключения.</param>
        /// <param name="description">Описание проверяемого параметра.</param>
        private static void EnsurePositiveFinite(
            double value,
            string parameterName,
            string description)
        {
            if (value <= 0.0
                || double.IsNaN(value)
                || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    $"{description} должен быть положительным числом.");
            }
        }

        /// <summary>
        /// Получает интерфейс параметров сущности КОМПАС-3D с проверкой.
        /// </summary>
        /// <typeparam name="TDefinition">
        /// Тип интерфейса параметров сущности.
        /// </typeparam>
        /// <param name="entity">Сущность дерева построения.</param>
        /// <param name="entityName">Название сущности для ошибки.</param>
        /// <returns>Интерфейс параметров сущности.</returns>
        private static TDefinition GetDefinition<TDefinition>(
            ksEntity entity,
            string entityName)
            where TDefinition : class
        {
            TDefinition definition = entity.GetDefinition() as TDefinition;
            if (definition == null)
            {
                throw new InvalidOperationException(
                    $"Не удалось получить параметры элемента «{entityName}».");
            }

            return definition;
        }

        /// <summary>
        /// Фиксирует созданный элемент в дереве построения детали.
        /// </summary>
        /// <param name="entity">Фиксируемая сущность.</param>
        /// <param name="operationName">Название операции для ошибки.</param>
        private static void CommitEntity(
            ksEntity entity,
            string operationName)
        {
            if (!entity.Create())
            {
                throw new InvalidOperationException(
                    $"Операция «{operationName}» завершилась ошибкой.");
            }
        }

        /// <summary>
        /// Проверяет и повторно активирует существующее подключение к САПР.
        /// </summary>
        /// <returns>
        /// <c>true</c>, если существующая сессия КОМПАС-3D активна.
        /// </returns>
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

        /// <summary>
        /// Создаёт новую сущность в корневом компоненте детали с проверкой.
        /// </summary>
        /// <param name="entityType">Тип создаваемой 3D-сущности.</param>
        /// <param name="entityName">Название сущности для ошибки.</param>
        /// <returns>Созданная сущность <see cref="ksEntity"/>.</returns>
        private ksEntity CreateEntity(Obj3dType entityType, string entityName)
        {
            ksEntity entity = (ksEntity)_part.NewEntity((short)entityType);
            if (entity == null)
            {
                throw new InvalidOperationException(
                    $"Не удалось создать сущность «{entityName}» в детали.");
            }

            return entity;
        }

        /// <summary>
        /// Возвращает плоскость XOY или создаёт смещённую плоскость по оси Z.
        /// </summary>
        /// <param name="offsetZ">Смещение от плоскости XOY, мм.</param>
        /// <returns>Целевая плоскость для размещения эскиза.</returns>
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

            ksEntity offsetPlane = CreateEntity(
                Obj3dType.o3d_planeOffset,
                "смещённая плоскость");
            ksPlaneOffsetDefinition planeDef =
                GetDefinition<ksPlaneOffsetDefinition>(
                    offsetPlane,
                    "смещённая плоскость");

            planeDef.SetPlane(basePlane);
            planeDef.direction = offsetZ > 0.0;
            planeDef.offset = Math.Abs(offsetZ);
            offsetPlane.hidden = true;

            CommitEntity(offsetPlane, "создание смещённой плоскости");
            return offsetPlane;
        }

        /// <summary>
        /// Выполняет базовую операцию выдавливания активного эскиза.
        /// </summary>
        /// <param name="depth">Глубина базового выдавливания, мм.</param>
        private void CreateBaseExtrusion(double depth)
        {
            ksEntity extrusion = CreateEntity(
                Obj3dType.o3d_baseExtrusion,
                "базовое выдавливание");
            ksBaseExtrusionDefinition extrusionDef =
                GetDefinition<ksBaseExtrusionDefinition>(
                    extrusion,
                    "базовое выдавливание");

            extrusionDef.directionType = (short)Direction_Type.dtNormal;
            extrusionDef.SetSideParam(
                true,
                (short)End_Type.etBlind,
                depth,
                0.0,
                false);
            extrusionDef.SetThinParam(false, 0, 0.0, 0.0);
            extrusionDef.SetSketch(_currentSketch);

            CommitEntity(extrusion, "базовое выдавливание");
        }

        /// <summary>
        /// Выполняет операцию приклеивания выдавливанием активного эскиза.
        /// </summary>
        /// <param name="depth">Глубина приклеивания, мм.</param>
        private void CreateBossExtrusion(double depth)
        {
            ksEntity extrusion = CreateEntity(
                Obj3dType.o3d_bossExtrusion,
                "приклеивание выдавливанием");
            ksBossExtrusionDefinition extrusionDef =
                GetDefinition<ksBossExtrusionDefinition>(
                    extrusion,
                    "приклеивание выдавливанием");

            extrusionDef.directionType = (short)Direction_Type.dtNormal;
            extrusionDef.SetSideParam(
                true,
                (short)End_Type.etBlind,
                depth,
                0.0,
                false);
            extrusionDef.SetThinParam(false, 0, 0.0, 0.0);
            extrusionDef.SetSketch(_currentSketch);

            CommitEntity(extrusion, "приклеивание выдавливанием");
        }

        /// <summary>
        /// Завершает режим редактирования активного эскиза.
        /// </summary>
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

        /// <summary>
        /// Сбрасывает ссылки на текущий эскиз и его 2D-документ.
        /// </summary>
        private void ResetSketchState()
        {
            _currentSketch = null;
            _currentSketchDefinition = null;
            _currentDocument2D = null;
        }

        /// <summary>
        /// Сбрасывает состояние COM-сессии после закрытия КОМПАС-3D.
        /// </summary>
        private void ResetCadState()
        {
            ResetSketchState();
            _part = null;
            _document3D = null;
            _kompas = null;
        }

        /// <summary>
        /// Проверяет наличие активного подключения к КОМПАС-3D.
        /// </summary>
        private void EnsureConnected()
        {
            if (_kompas == null)
            {
                throw new InvalidOperationException(
                    "Нет подключения к КОМПАС-3D.");
            }
        }

        /// <summary>
        /// Проверяет наличие созданного документа детали и его компонента.
        /// </summary>
        private void EnsurePartCreated()
        {
            if (_part == null || _document3D == null)
            {
                throw new InvalidOperationException(
                    "Документ детали не создан.");
            }
        }

        /// <summary>
        /// Проверяет, что активный эскиз открыт в режиме редактирования.
        /// </summary>
        private void EnsureSketchOpened()
        {
            if (_currentDocument2D == null)
            {
                throw new InvalidOperationException(
                    "Эскиз не открыт для редактирования.");
            }
        }

        /// <summary>
        /// Проверяет наличие активного эскиза перед 3D-операцией.
        /// </summary>
        /// <param name="operationName">Название операции для ошибки.</param>
        private void EnsureActiveSketch(string operationName)
        {
            if (_currentSketch == null)
            {
                throw new InvalidOperationException(
                    $"Отсутствует активный эскиз для «{operationName}».");
            }
        }
    }
}
