namespace FeederVisionPlacer.Models;

/// <summary>
/// 物料信息
/// </summary>
public class MaterialInfo
{
    /// <summary>物料ID</summary>
    public int Id { get; set; }
    /// <summary>物料在振动盘上的X坐标 (mm)</summary>
    public double X { get; set; }
    /// <summary>物料在振动盘上的Y坐标 (mm)</summary>
    public double Y { get; set; }
    /// <summary>物料旋转角度 (度)</summary>
    public double Angle { get; set; }
    /// <summary>物料宽度 (mm)</summary>
    public double Width { get; set; }
    /// <summary>物料高度 (mm)</summary>
    public double Height { get; set; }
    /// <summary>是否已被抓取</summary>
    public bool IsGrabbed { get; set; }
    /// <summary>置信度 (0-1)</summary>
    public double Confidence { get; set; }
}

/// <summary>
/// 料盘格子状态
/// </summary>
public class TrayCell
{
    /// <summary>行索引 (0-based)</summary>
    public int Row { get; set; }
    /// <summary>列索引 (0-based)</summary>
    public int Col { get; set; }
    /// <summary>是否已放置物料</summary>
    public bool IsOccupied { get; set; }
    /// <summary>放置的物料信息</summary>
    public MaterialInfo? Material { get; set; }
    /// <summary>放置位姿 (机器人基坐标系)</summary>
    public RobotPose PlacePose { get; set; } = new();
}

/// <summary>
/// 料盘信息
/// </summary>
public class TrayInfo
{
    /// <summary>行数</summary>
    public int Rows { get; set; } = 4;
    /// <summary>列数</summary>
    public int Cols { get; set; } = 6;
    /// <summary>格子宽度 (mm)</summary>
    public double CellWidth { get; set; } = 50;
    /// <summary>格子高度 (mm)</summary>
    public double CellHeight { get; set; } = 50;
    /// <summary>格子深度 (mm)</summary>
    public double CellDepth { get; set; } = 30;
    /// <summary>格子间距 (mm)</summary>
    public double CellGap { get; set; } = 5;
    /// <summary>料盘原点X (机器人基坐标系, mm) - 料盘在机器人右侧</summary>
    public double OriginX { get; set; } = 450;
    /// <summary>料盘原点Y (机器人基坐标系, mm) - 料盘在机器人前方</summary>
    public double OriginY { get; set; } = -50;
    /// <summary>料盘原点Z (机器人基坐标系, mm)</summary>
    public double OriginZ { get; set; } = 50;
    /// <summary>格子列表</summary>
    public List<TrayCell> Cells { get; set; } = [];

    /// <summary>初始化格子</summary>
    public void InitializeCells()
    {
        Cells.Clear();
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                Cells.Add(new TrayCell
                {
                    Row = r,
                    Col = c,
                    PlacePose = new RobotPose
                    {
                        X = (OriginX + c * (CellWidth + CellGap)) / 1000.0,
                        Y = (OriginY + r * (CellHeight + CellGap)) / 1000.0,
                        Z = OriginZ / 1000.0,
                        RX = 0, RY = 0, RZ = 0
                    }
                });
            }
        }
    }

    /// <summary>获取下一个空位</summary>
    public TrayCell? GetNextEmptyCell()
    {
        return Cells.FirstOrDefault(c => !c.IsOccupied);
    }

    /// <summary>已放置数量</summary>
    public int OccupiedCount => Cells.Count(c => c.IsOccupied);

    /// <summary>总格数</summary>
    public int TotalCount => Cells.Count;

    /// <summary>是否已满</summary>
    public bool IsFull => OccupiedCount >= TotalCount;
}
