using System.Drawing.Drawing2D;

namespace GitExtensions.Plugins.GitStatistics.PieChart;

/// <summary>
///     Object representing 3D pie.
/// </summary>
public sealed class PieSlice : IDisposable
{
    /// <summary>
    ///     Angle offset used to define reference angle for gradual shadow.
    /// </summary>
    private const float _shadowAngle = 20F;

    /// <summary>
    ///     Actual start angle.
    /// </summary>
    private readonly float _actualStartAngle;

    /// <summary>
    ///     Actual sweep angle.
    /// </summary>
    private readonly float _actualSweepAngle;

    /// <summary>
    ///     Style used for shadow.
    /// </summary>
    private readonly ShadowStyle _shadowStyle;

    /// <summary>
    ///     Color of the surface.
    /// </summary>
    private readonly Color _surfaceColor;

    /// <summary>
    ///     <c>Brush</c> used to render slice ending cut side.
    /// </summary>
    private Brush? _brushEndSide;

    /// <summary>
    ///     <c>Brush</c> used to render pie slice periphery (cylinder outer surface).
    /// </summary>
    private Brush? _brushPeripherySurface;

    /// <summary>
    ///     <c>Brush</c> used to render slice starting cut side.
    /// </summary>
    private Brush? _brushStartSide;

    /// <summary>
    ///     <c>Brush</c> used to render slice top surface.
    /// </summary>
    private Brush? _brushSurface;

    /// <summary>
    ///     <c>Brush</c> used to render slice top surface when highlighted.
    /// </summary>
    private Brush? _brushSurfaceHighlighted;

    /// <summary>
    ///     <c>PointF</c> corresponding to pie slice center.
    /// </summary>
    private PointF _center;

    /// <summary>
    ///     <c>PointF</c> corresponding to the lower pie slice center.
    /// </summary>
    private PointF _centerBelow;

    /// <summary>
    ///     <c>Quadrilateral</c> representing the end side.
    /// </summary>
    private Quadrilateral _endSide = Quadrilateral.Empty;

    /// <summary>
    ///     <c>Pen</c> object used to draw pie slice edges.
    /// </summary>
    private Pen? _pen;

    /// <summary>
    ///     <c>PointF</c> on the periphery corresponding to the end cut
    ///     side.
    /// </summary>
    private PointF _pointEnd;

    /// <summary>
    ///     <c>PointF</c> on the periphery corresponding to the end cut
    ///     side.
    /// </summary>
    private PointF _pointEndBelow;

    /// <summary>
    ///     <c>PointF</c> on the periphery corresponding to the start cut
    ///     side.
    /// </summary>
    private PointF _pointStart;

    /// <summary>
    ///     <c>PointF</c> on the periphery corresponding to the start cut
    ///     side.
    /// </summary>
    private PointF _pointStartBelow;

    /// <summary>
    ///     <c>Quadrilateral</c> representing the start side.
    /// </summary>
    private Quadrilateral _startSide = Quadrilateral.Empty;

    /// <summary>
    ///     Initializes a new instance of flat <c>PieSlice</c> class with given
    ///     bounds and visual style.
    /// </summary>
    /// <param name="xBoundingRect">
    ///     x-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="yBoundingRect">
    ///     y-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="widthBoundingRect">
    ///     Width of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="heightBoundingRect">
    ///     Height of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="startAngle">
    ///     Starting angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="surfaceColor">
    ///     Color used to paint the pie slice.
    /// </param>
    public PieSlice(
        float xBoundingRect, float yBoundingRect, float widthBoundingRect,
        float heightBoundingRect, float startAngle, float sweepAngle, Color surfaceColor)
        : this(
            xBoundingRect, yBoundingRect, widthBoundingRect, heightBoundingRect, 0F, startAngle, sweepAngle,
            surfaceColor, ShadowStyle.NoShadow, EdgeColorType.NoEdge)
    {
    }

    /// <summary>
    ///     Initializes a new instance of <c>PieSlice</c> class with given
    ///     bounds and visual style.
    /// </summary>
    /// <param name="xBoundingRect">
    ///     x-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="yBoundingRect">
    ///     y-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="widthBoundingRect">
    ///     Width of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="heightBoundingRect">
    ///     Height of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Height of the pie slice.
    /// </param>
    /// <param name="startAngle">
    ///     Starting angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="surfaceColor">
    ///     Color used to paint the pie slice.
    /// </param>
    /// <param name="shadowStyle">
    ///     Shadow style used for slice rendering.
    /// </param>
    /// <param name="edgeColorType">
    ///     Edge color style used for slice rendering.
    /// </param>
    public PieSlice(
        float xBoundingRect, float yBoundingRect, float widthBoundingRect,
        float heightBoundingRect, float sliceHeight, float startAngle, float sweepAngle,
        Color surfaceColor, ShadowStyle shadowStyle, EdgeColorType edgeColorType)
    {
        // set some persistent values
        _actualStartAngle = startAngle;
        _actualSweepAngle = sweepAngle;
        _surfaceColor = surfaceColor;
        _shadowStyle = shadowStyle;

        // create pens for rendering
        Color edgeLineColor = EdgeColor.GetRenderingColor(edgeColorType, surfaceColor);
        _pen = new Pen(edgeLineColor) { LineJoin = LineJoin.Round };
        InitializePieSlice(xBoundingRect, yBoundingRect, widthBoundingRect, heightBoundingRect, sliceHeight);
    }

    /// <summary>
    ///     Initializes a new instance of <c>PieSlice</c> class with given
    ///     bounds and visual style.
    /// </summary>
    /// <param name="boundingRect">
    ///     Bounding rectangle used to draw the top surface of the slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Pie slice height.
    /// </param>
    /// <param name="startAngle">
    ///     Starting angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="surfaceColor">
    ///     Color used to render pie slice surface.
    /// </param>
    /// <param name="shadowStyle">
    ///     Shadow style used in rendering.
    /// </param>
    /// <param name="edgeColorType">
    ///     Edge color type used for rendering.
    /// </param>
    public PieSlice(
        RectangleF boundingRect, float sliceHeight, float startAngle, float sweepAngle,
        Color surfaceColor, ShadowStyle shadowStyle, EdgeColorType edgeColorType)
        : this(
            boundingRect.X, boundingRect.Y, boundingRect.Width, boundingRect.Height, sliceHeight, startAngle,
            sweepAngle, surfaceColor, shadowStyle, edgeColorType)
    {
    }

    /// <summary>
    ///     Initializes a new instance of <c>PieSlice</c> class with given
    ///     bounds and visual style.
    /// </summary>
    /// <param name="xBoundingRect">
    ///     x-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="yBoundingRect">
    ///     y-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="widthBoundingRect">
    ///     Width of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="heightBoundingRect">
    ///     Height of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Height of the pie slice.
    /// </param>
    /// <param name="startAngle">
    ///     Starting angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="surfaceColor">
    ///     Color used to render pie slice surface.
    /// </param>
    /// <param name="shadowStyle">
    ///     Shadow style used in rendering.
    /// </param>
    /// <param name="edgeColorType">
    ///     Edge color type used for rendering.
    /// </param>
    /// <param name="edgeLineWidth">
    ///     Edge line width.
    /// </param>
    public PieSlice(
        float xBoundingRect, float yBoundingRect, float widthBoundingRect,
        float heightBoundingRect, float sliceHeight, float startAngle, float sweepAngle,
        Color surfaceColor, ShadowStyle shadowStyle, EdgeColorType edgeColorType, float edgeLineWidth)
        : this(
            xBoundingRect, yBoundingRect, widthBoundingRect, heightBoundingRect,
            sliceHeight, startAngle, sweepAngle, surfaceColor, shadowStyle, edgeColorType)
    {
        _pen!.Width = edgeLineWidth;
    }

    /// <summary>
    ///     Initializes a new instance of <c>PieSlice</c> class with given
    ///     bounds and visual style.
    /// </summary>
    /// <param name="boundingRect">
    ///     Bounding rectangle used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Pie slice height.
    /// </param>
    /// <param name="startAngle">
    ///     Starting angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle (in degrees) of the pie slice.
    /// </param>
    /// <param name="surfaceColor">
    ///     Color used to render pie slice surface.
    /// </param>
    /// <param name="shadowStyle">
    ///     Shadow style used in rendering.
    /// </param>
    /// <param name="edgeColorType">
    ///     Edge color type used for rendering.
    /// </param>
    /// <param name="edgeLineWidth">
    ///     Edge line width.
    /// </param>
    public PieSlice(
        Rectangle boundingRect, float sliceHeight, float startAngle, float sweepAngle,
        Color surfaceColor, ShadowStyle shadowStyle, EdgeColorType edgeColorType,
        float edgeLineWidth)
        : this(
            boundingRect.X, boundingRect.Y, boundingRect.Width, boundingRect.Height, sliceHeight, startAngle,
            sweepAngle, surfaceColor, shadowStyle, edgeColorType, edgeLineWidth)
    {
    }

    /// <summary>
    ///     Gets starting angle (in degrees) of the pie slice.
    /// </summary>
    public float StartAngle { get; protected set; }

    /// <summary>
    ///     Gets sweep angle (in degrees) of the pie slice.
    /// </summary>
    public float SweepAngle { get; protected set; }

    /// <summary>
    ///     Gets ending angle (in degrees) of the pie slice.
    /// </summary>
    public float EndAngle
    {
        get => (StartAngle + SweepAngle) % 360;
    }

    /// <summary>
    ///     Gets or sets the bounding rectangle.
    /// </summary>
    internal RectangleF BoundingRectangle { get; set; }

    /// <summary>
    ///     Gets or sets the slice height.
    /// </summary>
    internal float SliceHeight { get; set; }

    #region IDisposable Members

    /// <summary>
    ///     Disposes of all resources used by <c>PieSlice</c> object.
    /// </summary>
    public void Dispose()
    {
        _pen?.Dispose();
        _pen = null;

        DisposeBrushes();
        GC.SuppressFinalize(this);
    }

    #endregion

    /// <summary>
    ///     Draws the pie slice.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> used to draw the pie slice.
    /// </param>
    public void Draw(Graphics graphics)
    {
        // first draw wedge sides
        DrawVisibleStartSide(graphics);
        DrawVisibleEndSide(graphics);
        DrawVisiblePeriphery(graphics);

        // draw the top pie slice
        DrawTop(graphics);
    }

    /// <summary>
    ///     Checks if given pie slice contains given point.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point given is contained within the slice.
    /// </returns>
    public bool Contains(PointF point)
    {
        if (PieSliceContainsPoint(point))
        {
            return true;
        }

        if (PeripheryContainsPoint(point))
        {
            return true;
        }

        return _startSide.Contains(point) || _endSide.Contains(point);
    }

    /// <summary>
    ///     Splits a pie slice into two on the split angle.
    /// </summary>
    /// <param name="splitAngle">
    ///     Angle at which splitting is performed.
    /// </param>
    /// <returns>
    ///     An array of two pie  slices.
    /// </returns>
    internal PieSlice[] Split(float splitAngle)
    {
        float transformedSplitAngle = TransformAngle(splitAngle);
        PieSlice pieSlice1 = (PieSlice)MemberwiseClone();
        pieSlice1.StartAngle = transformedSplitAngle;
        pieSlice1.SweepAngle = (StartAngle + SweepAngle - transformedSplitAngle) % 360;
        pieSlice1.InitializeSides();
        PieSlice pieSlice2 = (PieSlice)MemberwiseClone();
        pieSlice2.SweepAngle = (transformedSplitAngle - StartAngle + 360) % 360;
        pieSlice2.InitializeSides();
        return [pieSlice1, pieSlice2];
    }

    /// <summary>
    ///     Readjusts the pie slice to fit new bounding rectangle provided.
    /// </summary>
    /// <param name="xBoundingRect">
    ///     x-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="yBoundingRect">
    ///     y-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="widthBoundingRect">
    ///     Width of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="heightBoundingRect">
    ///     Height of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Height of the pie slice.
    /// </param>
    internal void Readjust(
        float xBoundingRect, float yBoundingRect, float widthBoundingRect,
        float heightBoundingRect, float sliceHeight)
    {
        InitializePieSlice(xBoundingRect, yBoundingRect, widthBoundingRect, heightBoundingRect, sliceHeight);
    }

    /// <summary>
    ///     Draws visible start side.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> used to draw the pie slice.
    /// </param>
    internal void DrawVisibleStartSide(Graphics graphics)
    {
        Validates.NotNull(_pen);
        Validates.NotNull(_brushStartSide);
        _startSide.Draw(graphics, _pen, _brushStartSide);
    }

    /// <summary>
    ///     Draws visible end side.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> used to draw the pie slice.
    /// </param>
    internal void DrawVisibleEndSide(Graphics graphics)
    {
        Validates.NotNull(_pen);
        Validates.NotNull(_brushEndSide);
        _endSide.Draw(graphics, _pen, _brushEndSide);
    }

    /// <summary>
    ///     Draws visible outer periphery of the pie slice.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> used to draw the pie slice.
    /// </param>
    internal void DrawVisiblePeriphery(Graphics graphics)
    {
        Validates.NotNull(_pen);
        Validates.NotNull(_brushPeripherySurface);
        IEnumerable<PeripherySurfaceBounds> peripherySurfaceBounds = GetVisiblePeripherySurfaceBounds();
        foreach (PeripherySurfaceBounds surfaceBounds in peripherySurfaceBounds)
        {
            DrawCylinderSurfaceSection(
                graphics,
                _pen,
                _brushPeripherySurface,
                surfaceBounds.StartAngle,
                surfaceBounds.EndAngle,
                surfaceBounds.StartPoint,
                surfaceBounds.EndPoint);
        }
    }

    /// <summary>
    ///     Draws the top of the pie slice.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> used to draw the pie slice.
    /// </param>
    internal void DrawTop(Graphics graphics)
    {
        Validates.NotNull(_brushSurface);
        Validates.NotNull(_pen);

        graphics.FillPie(
            _brushSurface,
            BoundingRectangle.X,
            BoundingRectangle.Y,
            BoundingRectangle.Width,
            BoundingRectangle.Height,
            StartAngle,
            SweepAngle);
        graphics.DrawPie(_pen, BoundingRectangle, StartAngle, SweepAngle);
    }

    /// <summary>
    ///     Calculates the smallest rectangle into which this pie slice fits.
    /// </summary>
    /// <returns>
    ///     <c>RectangleF</c> into which this pie slice fits exactly.
    /// </returns>
    internal RectangleF GetFittingRectangle()
    {
        RectangleF boundingRectangle = new(_pointStart.X, _pointStart.Y, 0, 0);
        if (StartAngle == 0F || StartAngle + SweepAngle >= 360)
        {
            GraphicsUtil.IncludePointX(ref boundingRectangle, BoundingRectangle.Right);
        }

        if ((StartAngle <= 90 && StartAngle + SweepAngle >= 90) || StartAngle + SweepAngle >= 450)
        {
            GraphicsUtil.IncludePointY(ref boundingRectangle, BoundingRectangle.Bottom + SliceHeight);
        }

        if ((StartAngle <= 180 && StartAngle + SweepAngle >= 180) || StartAngle + SweepAngle >= 540)
        {
            GraphicsUtil.IncludePointX(ref boundingRectangle, BoundingRectangle.Left);
        }

        if ((StartAngle <= 270 && StartAngle + SweepAngle >= 270) || StartAngle + SweepAngle >= 630)
        {
            GraphicsUtil.IncludePointY(ref boundingRectangle, BoundingRectangle.Top);
        }

        GraphicsUtil.IncludePoint(ref boundingRectangle, _center);
        GraphicsUtil.IncludePoint(ref boundingRectangle, _centerBelow);
        GraphicsUtil.IncludePoint(ref boundingRectangle, _pointStart);
        GraphicsUtil.IncludePoint(ref boundingRectangle, _pointStartBelow);
        GraphicsUtil.IncludePoint(ref boundingRectangle, _pointEnd);
        GraphicsUtil.IncludePoint(ref boundingRectangle, _pointEndBelow);
        return boundingRectangle;
    }

    /// <summary>
    ///     Checks if given point is contained inside the pie slice.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check for.
    /// </param>
    /// <returns>
    ///     <c>true</c> if given point is inside the pie slice.
    /// </returns>
    internal bool PieSliceContainsPoint(PointF point)
    {
        return PieSliceContainsPoint(
            point,
            BoundingRectangle.X,
            BoundingRectangle.Y,
            BoundingRectangle.Width,
            BoundingRectangle.Height,
            StartAngle,
            SweepAngle);
    }

    /// <summary>
    ///     Checks if given point is contained by cylinder periphery.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check for.
    /// </param>
    /// <returns>
    ///     <c>true</c> if given point is inside the cylinder periphery.
    /// </returns>
    internal bool PeripheryContainsPoint(PointF point)
    {
        IEnumerable<PeripherySurfaceBounds> peripherySurfaceBounds = GetVisiblePeripherySurfaceBounds();
        foreach (PeripherySurfaceBounds surfaceBounds in peripherySurfaceBounds)
        {
            if (CylinderSurfaceSectionContainsPoint(
                    point,
                    surfaceBounds.StartPoint,
                    surfaceBounds.EndPoint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Checks if point provided is inside pie slice start cut side.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point is inside the start side.
    /// </returns>
    internal bool StartSideContainsPoint(PointF point)
    {
        return SliceHeight > 0 && _startSide.Contains(point);
    }

    /// <summary>
    ///     Checks if point provided is inside pie slice end cut side.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point is inside the end side.
    /// </returns>
    internal bool EndSideContainsPoint(PointF point)
    {
        return SliceHeight > 0 && _endSide.Contains(point);
    }

    /// <summary>
    ///     Checks if bottom side of the pie slice contains the point.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point is inside the bottom of the pie slice.
    /// </returns>
    internal bool BottomSurfaceSectionContainsPoint(PointF point)
    {
        return SliceHeight > 0 &&
               PieSliceContainsPoint(
                   point, BoundingRectangle.X, BoundingRectangle.Y + SliceHeight,
                   BoundingRectangle.Width, BoundingRectangle.Height, StartAngle,
                   SweepAngle);
    }

    /// <summary>
    ///     Creates brushes used to render the pie slice.
    /// </summary>
    /// <param name="surfaceColor">
    ///     Color used for rendering.
    /// </param>
    /// <param name="shadowStyle">
    ///     Shadow style used for rendering.
    /// </param>
    private void CreateSurfaceBrushes(Color surfaceColor, ShadowStyle shadowStyle)
    {
        DisposeBrushes();
        _brushSurface = new SolidBrush(surfaceColor);
        _brushSurfaceHighlighted =
            new SolidBrush(
                ColorUtil.CreateColorWithCorrectedLightness(
                    surfaceColor,
                    ColorUtil.BrightnessEnhancementFactor1));
        switch (shadowStyle)
        {
            case ShadowStyle.NoShadow:
                _brushStartSide = _brushEndSide = _brushPeripherySurface = new SolidBrush(surfaceColor);
                break;
            case ShadowStyle.UniformShadow:
                _brushStartSide =
                    _brushEndSide =
                        _brushPeripherySurface =
                            new SolidBrush(
                                ColorUtil.CreateColorWithCorrectedLightness(
                                    surfaceColor,
                                    -ColorUtil.BrightnessEnhancementFactor1));
                break;
            case ShadowStyle.GradualShadow:
                double angle = StartAngle - 180 - _shadowAngle;
                if (angle < 0)
                {
                    angle += 360;
                }

                _brushStartSide = CreateBrushForSide(surfaceColor, angle);
                angle = StartAngle + SweepAngle - _shadowAngle;
                if (angle < 0)
                {
                    angle += 360;
                }

                _brushEndSide = CreateBrushForSide(surfaceColor, angle);
                _brushPeripherySurface = CreateBrushForPeriphery(surfaceColor);
                break;
        }
    }

    /// <summary>
    ///     Disposes of brush objects.
    /// </summary>
    private void DisposeBrushes()
    {
        _brushSurface?.Dispose();
        _brushSurface = null;
        _brushStartSide?.Dispose();
        _brushStartSide = null;
        _brushEndSide?.Dispose();
        _brushEndSide = null;
        _brushPeripherySurface?.Dispose();
        _brushPeripherySurface = null;
    }

    /// <summary>
    ///     Creates a brush for start and end sides of the pie slice for
    ///     gradual  shade.
    /// </summary>
    /// <param name="color">
    ///     Color used for pie slice rendering.
    /// </param>
    /// <param name="angle">
    ///     Angle of the surface.
    /// </param>
    /// <returns>
    ///     <c>Brush</c> object.
    /// </returns>
    private static Brush CreateBrushForSide(Color color, double angle)
    {
        double d = 1 - (0.8 * Math.Cos(angle * Math.PI / 180));
        return
            new SolidBrush(
                ColorUtil.CreateColorWithCorrectedLightness(
                    color,
                    -(float)(ColorUtil.BrightnessEnhancementFactor1 * d)));
    }

    /// <summary>
    ///     Creates a brush for outer periphery of the pie slice used for
    ///     gradual shadow.
    /// </summary>
    /// <param name="color">
    ///     Color used for pie slice rendering.
    /// </param>
    /// <returns>
    ///     <c>Brush</c> object.
    /// </returns>
    private Brush CreateBrushForPeriphery(Color color)
    {
        Color color1 =
            ColorUtil.CreateColorWithCorrectedLightness(
                color,
                -ColorUtil.BrightnessEnhancementFactor1 / 2);
        Color color2 =
            ColorUtil.CreateColorWithCorrectedLightness(
                color,
                -ColorUtil.BrightnessEnhancementFactor1);
        return
            new LinearGradientBrush(
                BoundingRectangle,
                Color.Blue,
                Color.White,
                LinearGradientMode.Horizontal)
            {
                InterpolationColors =
                    new ColorBlend { Colors = [color1, color, color2], Positions = [0F, 0.1F, 1.0F] }
            };
    }

    /// <summary>
    ///     Draws the outer periphery of the pie slice.
    /// </summary>
    /// <param name="graphics">
    ///     <c>Graphics</c> object used to draw the surface.
    /// </param>
    /// <param name="pen">
    ///     <c>Pen</c> used to draw outline.
    /// </param>
    /// <param name="brush">
    ///     <c>Brush</c> used to fill the quadrilateral.
    /// </param>
    /// <param name="startAngle">
    ///     Start angle (in degrees) of the periphery section.
    /// </param>
    /// <param name="endAngle">
    ///     End angle (in degrees) of the periphery section.
    /// </param>
    /// <param name="pointStart">
    ///     Point representing the start of the periphery.
    /// </param>
    /// <param name="pointEnd">
    ///     Point representing the end of the periphery.
    /// </param>
    private void DrawCylinderSurfaceSection(
        Graphics graphics, Pen pen, Brush brush, float startAngle,
        float endAngle, PointF pointStart, PointF pointEnd)
    {
        GraphicsPath path = CreatePathForCylinderSurfaceSection(startAngle, endAngle, pointStart, pointEnd);
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
    }

    /// <summary>
    ///     Transforms actual angle to angle used for rendering. They are
    ///     different because of perspective.
    /// </summary>
    /// <param name="angle">
    ///     Actual angle.
    /// </param>
    /// <returns>
    ///     Rendering angle.
    /// </returns>
    private float TransformAngle(float angle)
    {
        double x = BoundingRectangle.Width * Math.Cos(angle * Math.PI / 180);
        double y = BoundingRectangle.Height * Math.Sin(angle * Math.PI / 180);
        float result = (float)(Math.Atan2(y, x) * 180 / Math.PI);
        if (result < 0)
        {
            return result + 360;
        }

        return result;
    }

    /// <summary>
    ///     Calculates the point on ellipse periphery for angle.
    /// </summary>
    /// <param name="xCenter">
    ///     x-coordinate of the center of the ellipse.
    /// </param>
    /// <param name="yCenter">
    ///     y-coordinate of the center of the ellipse.
    /// </param>
    /// <param name="semiMajor">
    ///     Horizontal semi-axis.
    /// </param>
    /// <param name="semiMinor">
    ///     Vertical semi-axis.
    /// </param>
    /// <param name="angleDegrees">
    ///     Angle (in degrees) for which corresponding periphery point has to
    ///     be obtained.
    /// </param>
    /// <returns>
    ///     <c>PointF</c> on the ellipse.
    /// </returns>
    private static PointF PeripheralPoint(
        float xCenter, float yCenter, float semiMajor, float semiMinor,
        float angleDegrees)
    {
        double angleRadians = angleDegrees * Math.PI / 180;
        return new PointF(
            xCenter + (float)(semiMajor * Math.Cos(angleRadians)),
            yCenter + (float)(semiMinor * Math.Sin(angleRadians)));
    }

    /// <summary>
    ///     Initializes pie bounding rectangle, pie height, corners
    ///     coordinates and brushes used for rendering.
    /// </summary>
    /// <param name="xBoundingRect">
    ///     x-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="yBoundingRect">
    ///     y-coordinate of the upper-left corner of the rectangle that is
    ///     used to draw the top surface of the pie slice.
    /// </param>
    /// <param name="widthBoundingRect">
    ///     Width of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="heightBoundingRect">
    ///     Height of the rectangle that is used to draw the top surface of
    ///     the pie slice.
    /// </param>
    /// <param name="sliceHeight">
    ///     Height of the pie slice.
    /// </param>
    private void InitializePieSlice(
        float xBoundingRect, float yBoundingRect, float widthBoundingRect,
        float heightBoundingRect, float sliceHeight)
    {
        // stores bounding rectangle and pie slice height
        BoundingRectangle =
            new RectangleF(xBoundingRect, yBoundingRect, widthBoundingRect, heightBoundingRect);
        SliceHeight = sliceHeight;

        // recalculates start and sweep angle used for rendering
        StartAngle = TransformAngle(_actualStartAngle);
        SweepAngle = _actualSweepAngle;
        if (SweepAngle % 180 != 0F)
        {
            SweepAngle = TransformAngle(_actualStartAngle + _actualSweepAngle) - StartAngle;
        }

        if (SweepAngle < 0)
        {
            SweepAngle += 360;
        }

        // recreates brushes
        CreateSurfaceBrushes(_surfaceColor, _shadowStyle);

        // calculates center and end points on periphery
        float xCenter = xBoundingRect + (widthBoundingRect / 2);
        float yCenter = yBoundingRect + (heightBoundingRect / 2);
        _center = new PointF(xCenter, yCenter);
        _centerBelow = new PointF(xCenter, yCenter + sliceHeight);
        _pointStart = PeripheralPoint(
            xCenter, yCenter, widthBoundingRect / 2, heightBoundingRect / 2,
            _actualStartAngle);
        _pointStartBelow = new PointF(_pointStart.X, _pointStart.Y + sliceHeight);
        _pointEnd = PeripheralPoint(
            xCenter, yCenter, widthBoundingRect / 2, heightBoundingRect / 2,
            _actualStartAngle + _actualSweepAngle);
        _pointEndBelow = new PointF(_pointEnd.X, _pointEnd.Y + sliceHeight);
        InitializeSides();
    }

    /// <summary>
    ///     Initializes start and end pie slice sides.
    /// </summary>
    private void InitializeSides()
    {
        _startSide = StartAngle is > 90 and < 270
            ? new Quadrilateral(
                _center, _pointStart, _pointStartBelow, _centerBelow,
                SweepAngle != 180)
            : Quadrilateral.Empty;

        _endSide = EndAngle is > 270 or < 90
            ? new Quadrilateral(
                _center, _pointEnd, _pointEndBelow, _centerBelow,
                SweepAngle != 180)
            : Quadrilateral.Empty;
    }

    /// <summary>
    ///     Gets an array of visible periphery bounds.
    /// </summary>
    /// <returns>
    ///     Array of <c>PeripherySurfaceBounds</c> objects.
    /// </returns>
    private IEnumerable<PeripherySurfaceBounds> GetVisiblePeripherySurfaceBounds()
    {
        List<PeripherySurfaceBounds> peripherySurfaceBounds = [];

        // outer periphery side is visible only when startAngle or endAngle
        // is between 0 and 180 degrees
        if (!(SweepAngle == 0 || (StartAngle >= 180 && StartAngle + SweepAngle <= 360)))
        {
            // draws the periphery from start angle to the end angle or left
            // edge, whichever comes first
            if (StartAngle < 180)
            {
                float fi1 = StartAngle;
                PointF x1 = new(_pointStart.X, _pointStart.Y);
                float fi2 = EndAngle;
                PointF x2 = new(_pointEnd.X, _pointEnd.Y);
                if (StartAngle + SweepAngle > 180)
                {
                    fi2 = 180;
                    x2.X = BoundingRectangle.X;
                    x2.Y = _center.Y;
                }

                peripherySurfaceBounds.Add(new PeripherySurfaceBounds(fi1, fi2, x1, x2));
            }

            // if lateral surface is visible from the right edge
            if (StartAngle + SweepAngle > 360)
            {
                const float fi1 = 0;
                PointF x1 = new(BoundingRectangle.Right, _center.Y);
                float fi2 = EndAngle;
                PointF x2 = new(_pointEnd.X, _pointEnd.Y);
                if (fi2 > 180)
                {
                    fi2 = 180;
                    x2.X = BoundingRectangle.Left;
                    x2.Y = _center.Y;
                }

                peripherySurfaceBounds.Add(new PeripherySurfaceBounds(fi1, fi2, x1, x2));
            }
        }

        return peripherySurfaceBounds;
    }

    /// <summary>
    ///     Creates <c>GraphicsPath</c> for cylinder surface section. This
    ///     path consists of two arcs and two vertical lines.
    /// </summary>
    /// <param name="startAngle">
    ///     Starting angle of the surface.
    /// </param>
    /// <param name="endAngle">
    ///     Ending angle of the surface.
    /// </param>
    /// <param name="pointStart">
    ///     Starting point on the cylinder surface.
    /// </param>
    /// <param name="pointEnd">
    ///     Ending point on the cylinder surface.
    /// </param>
    /// <returns>
    ///     <c>GraphicsPath</c> object representing the cylinder surface.
    /// </returns>
    private GraphicsPath CreatePathForCylinderSurfaceSection(
        float startAngle, float endAngle,
        PointF pointStart, PointF pointEnd)
    {
        GraphicsPath path = new();
        path.AddArc(BoundingRectangle, startAngle, endAngle - startAngle);
        path.AddLine(pointEnd.X, pointEnd.Y, pointEnd.X, pointEnd.Y + SliceHeight);
        path.AddArc(
            BoundingRectangle.X, BoundingRectangle.Y + SliceHeight, BoundingRectangle.Width,
            BoundingRectangle.Height, endAngle, startAngle - endAngle);
        path.AddLine(pointStart.X, pointStart.Y + SliceHeight, pointStart.X, pointStart.Y);
        return path;
    }

    /// <summary>
    ///     Checks if given point is contained within upper and lower pie
    ///     slice surfaces or within the outer slice brink.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> structure to check for.
    /// </param>
    /// <param name="point1">
    ///     Starting point on the periphery.
    /// </param>
    /// <param name="point2">
    ///     Ending point on the periphery.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point given is contained.
    /// </returns>
    private bool CylinderSurfaceSectionContainsPoint(PointF point, PointF point1, PointF point2)
    {
        if (SliceHeight > 0)
        {
            return Quadrilateral
                .Contains(
                    point,
                    [
                        point1,
                        new PointF(point1.X, point1.Y + SliceHeight),
                        new PointF(point2.X, point2.Y + SliceHeight),
                        point2
                    ]);
        }

        return false;
    }

    /// <summary>
    ///     Checks if point given is contained within the pie slice.
    /// </summary>
    /// <param name="point">
    ///     <c>PointF</c> to check for.
    /// </param>
    /// <param name="xBoundingRectangle">
    ///     x-coordinate of the rectangle that bounds the ellipse from which
    ///     slice is cut.
    /// </param>
    /// <param name="yBoundingRectangle">
    ///     y-coordinate of the rectangle that bounds the ellipse from which
    ///     slice is cut.
    /// </param>
    /// <param name="widthBoundingRectangle">
    ///     Width of the rectangle that bounds the ellipse from which
    ///     slice is cut.
    /// </param>
    /// <param name="heightBoundingRectangle">
    ///     Height of the rectangle that bounds the ellipse from which
    ///     slice is cut.
    /// </param>
    /// <param name="startAngle">
    ///     Start angle of the slice.
    /// </param>
    /// <param name="sweepAngle">
    ///     Sweep angle of the slice.
    /// </param>
    /// <returns>
    ///     <c>true</c> if point is contained within the slice.
    /// </returns>
    private static bool PieSliceContainsPoint(
        PointF point, float xBoundingRectangle, float yBoundingRectangle,
        float widthBoundingRectangle, float heightBoundingRectangle,
        float startAngle,
        float sweepAngle)
    {
        double a = widthBoundingRectangle / 2;
        double b = heightBoundingRectangle / 2;
        double x = point.X - xBoundingRectangle - a;
        double y = point.Y - yBoundingRectangle - b;
        double angle = Math.Atan2(y, x);
        if (angle < 0)
        {
            angle += 2 * Math.PI;
        }

        double angleDegrees = angle * 180 / Math.PI;

        // point is inside the pie slice only if between start and end angle
        if ((angleDegrees >= startAngle && angleDegrees <= startAngle + sweepAngle) ||
            (startAngle + sweepAngle > 360 && angleDegrees + 360 <= startAngle + sweepAngle))
        {
            // distance of the point from the ellipse centre
            double r = Math.Sqrt((y * y) + (x * x));
            double a2 = a * a;
            double b2 = b * b;
            double cosFi = Math.Cos(angle);
            double sinFi = Math.Sin(angle);

            // distance of the ellipse perimeter point
            double ellipseRadius = b * a / Math.Sqrt((b2 * cosFi * cosFi) + (a2 * sinFi * sinFi));
            return ellipseRadius > r;
        }

        return false;
    }

    #region Nested type: PeripherySurfaceBounds

    /// <summary>
    ///     Internal structure used to store periphery bounds data.
    /// </summary>
    private readonly struct PeripherySurfaceBounds(float startAngle, float endAngle, PointF startPoint, PointF endPoint)
    {
        public float StartAngle { get; } = startAngle;

        public float EndAngle { get; } = endAngle;

        public PointF StartPoint { get; } = startPoint;

        public PointF EndPoint { get; } = endPoint;
    }

    #endregion
}
