using System;
using System.IO;
using System.Linq;
using LitJson;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using NPOI.SS.Formula.Functions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class TableViewerWindow : EditorWindow 
{
    private List<string>       _columnNames = new List<string>();       // 表头
    private List<List<string>> _rowData     = new List<List<string>>(); // 表格数据
    private Vector2            _scrollPosVertical;                      // 垂直滚动
    private Vector2            _scrollPosHorizontal;                    // 水平滚动

    public static void Open(List<string> columnNames, List<List<string>> rowData)
    {
        // 打开一个新窗口
        var window = GetWindow<TableViewerWindow>("Table Viewer");
        window._columnNames = columnNames;
        window._rowData     = rowData;
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("表格数据查看器", EditorStyles.boldLabel);

        // 判断是否有数据
        if (_columnNames.Count > 0 && _rowData.Count > 0)
        {
            DrawTable();
        }
        else
        {
            GUILayout.Label("表格中无数据！", EditorStyles.helpBox);
        }
    }

    private void DrawTable()
    {
        // 动态计算滚动视图的高度：窗口高度减去表头和其他 GUI 控件的高度
        float dynamicHeight = position.height - 100; // 动态调整窗口高度

        // 垂直滚动视图
        _scrollPosVertical = GUILayout.BeginScrollView(_scrollPosVertical, GUILayout.Height(dynamicHeight));

        // 横向滚动视图
        _scrollPosHorizontal = GUILayout.BeginScrollView(_scrollPosHorizontal);

        // 绘制表头
        GUILayout.BeginHorizontal();
        for (int i = 0; i < _columnNames.Count; i++)
        {
            GUI.backgroundColor = Color.black;

            // 列头样式
            GUIStyle headerStyle = new GUIStyle(GUI.skin.box)
            {
                normal    = { textColor = Color.white }, // 白色字体
                alignment = TextAnchor.MiddleCenter,     // 居中对齐
                fontStyle = FontStyle.Bold               // 粘性字体加粗
            };

            GUILayout.Box(_columnNames[i], headerStyle, GUILayout.Width(100), GUILayout.Height(30));
        }

        GUILayout.EndHorizontal();

        // 绘制每一行数据
        for (int rowIndex = 0; rowIndex < _rowData.Count; rowIndex++)
        {
            GUILayout.BeginHorizontal();
            for (int colIndex = 0; colIndex < _rowData[rowIndex].Count; colIndex++)
            {
                // 交替改变颜色
                if (colIndex % 2 == 0)
                {
                    GUI.backgroundColor = new Color(0.8f, 0.8f, 0.8f); // 浅灰色
                }
                else
                {
                    GUI.backgroundColor = new Color(0.6f, 0.6f, 0.6f); // 深灰色
                }

                // 单元格样式
                GUIStyle cellStyle = new GUIStyle(GUI.skin.box)
                {
                    normal    = { textColor = Color.white }, // 白色字体
                    alignment = TextAnchor.MiddleCenter      // 居中对齐
                };

                GUILayout.Box(_rowData[rowIndex][colIndex], cellStyle, GUILayout.Width(100), GUILayout.Height(25));
            }

            GUILayout.EndHorizontal();
        }

        // 恢复颜色
        GUI.backgroundColor = Color.white;

        // 结束横向滚动视图
        GUILayout.EndScrollView();

        // 结束垂直滚动视图
        GUILayout.EndScrollView();
    }
}

public class ExcelViewerWindow : EditorWindow
{
    /// <summary>
    /// 导出 HTML 并通过 WebSocket 广播给客户端
    /// </summary>
    public void ExportHtmlAndBroadcast(string exportedContent)
    {
        // 保存 HTML 文件到本地
        string htmlFilePath = Path.Combine(Application.dataPath, "Exported.html");

        try
        {
            File.WriteAllText(htmlFilePath, exportedContent);
            Debug.Log($"HTML 文件已导出：{htmlFilePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"无法导出 HTML 文件: {ex.Message}");
            return;
        }

        // 通过 WebSocket 广播 HTML 内容
        // var rfWebSocketServer = RFWebSocketServer.I;
        // if (rfWebSocketServer != null)
        // {
        //     rfWebSocketServer.BroadcastHtmlContent(exportedContent);
        // }
        // else
        // {
        //     Debug.LogError("RFWebSocketServer 未找到，无法广播 HTML 内容");
        // }
    }


    [Button]
    public void GenerateAndBroadcastHtml()
    {
        // 示例 HTML 内容
        string htmlContent = @"
<!DOCTYPE html>
<html>
<head><title>动态 HTML 示例</title></head>
<body>
    <h1>Unity 广播的 HTML 内容！</h1>
    <p>时间: " + DateTime.Now.ToString() + @"</p>
</body>
</html>";


        // 调用方法导出并广播
        ExportHtmlAndBroadcast(HTMLfileContent().ToString());
    }

    private StringBuilder HTMLfileContent()
    {
        // 定义 HTML 内容
        StringBuilder htmlBuilder = new StringBuilder();
        htmlBuilder.AppendLine("<!DOCTYPE html>");
        htmlBuilder.AppendLine("<html lang='en'>");
        htmlBuilder.AppendLine("<head>");
        htmlBuilder.AppendLine("<meta charset='UTF-8'>");
        htmlBuilder.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
        htmlBuilder.AppendLine("<title>Excel Viewer</title>");
        htmlBuilder.AppendLine("<style>");
        htmlBuilder.AppendLine("table {border-collapse: collapse; width: 100%; margin: 20px 0;}");
        htmlBuilder.AppendLine("th, td {border: 1px solid #ddd; padding: 8px; text-align: center;}");
        htmlBuilder.AppendLine("th {background-color: #4CAF50; color: white;}");
        htmlBuilder.AppendLine("tr:nth-child(even) {background-color: #f2f2f2;}");
        htmlBuilder.AppendLine("tr:hover {background-color: #ddd;}");
        htmlBuilder.AppendLine("</style>");
        htmlBuilder.AppendLine("</head>");
        htmlBuilder.AppendLine("<body>");
        htmlBuilder.AppendLine("<h2 style='text-align:center;'>Excel 数据表</h2>");
        htmlBuilder.AppendLine("<table>");

        // 添加表头
        htmlBuilder.AppendLine("<tr>");
        foreach (var columnName in columnNames)
        {
            htmlBuilder.AppendLine($"<th>{columnName}</th>");
        }

        htmlBuilder.AppendLine("</tr>");

        // 添加数据行
        foreach (var row in rowData)
        {
            htmlBuilder.AppendLine("<tr>");
            foreach (var cell in row)
            {
                htmlBuilder.AppendLine($"<td>{cell}</td>");
            }

            htmlBuilder.AppendLine("</tr>");
        }

        htmlBuilder.AppendLine("</table>");
        htmlBuilder.AppendLine("</body>");
        htmlBuilder.AppendLine("</html>");

        return htmlBuilder;
    }

    private void GenerateHTMLFile()
    {
        // 保存为 HTML 文件
        string htmlFilePath = Path.Combine(Application.dataPath, "ExcelViewer.html");
        File.WriteAllText(htmlFilePath, HTMLfileContent().ToString());
        Debug.Log($"HTML 文件已生成: {htmlFilePath}");

        // 启动浏览器打开文件
        Process.Start(new ProcessStartInfo
        {
            FileName        = htmlFilePath,
            UseShellExecute = true // 必须开启以启动浏览器
        });
    }

    private static Dictionary<Type, IList> _registeredData      = new Dictionary<Type, IList>();
    private        int                     _lastRegisteredCount = 0;    // 用于检测数据更新
    private        Type                    _selectedType        = null; // 当前选择的类型
    private        IList                   _currentData         = null; // 当前显示的数据

    public static void RegisterData(Dictionary<Type, IList> q )
    {
        _registeredData = q;
        // 强制刷新窗口内容
        var window = GetWindow<ExcelViewerWindow>(false, "Excel Viewer", false);
        if (window != null)
        {
            window.Repaint(); // 触发窗口重绘
        }
    }

    void 显示注册数据的按钮()
    {
        GUILayout.Space(10);
        // 显示注册数据的按钮
        if (_registeredData != null && _registeredData.Count > 0)
        {
            GUILayout.Label("从已注册的数据中选择：", EditorStyles.label);

            foreach (var entry in _registeredData)
            {
                Type type = entry.Key;
                if (GUILayout.Button($"显示 {type.Name}"))
                {
                    _selectedType = type;
                    _currentData  = entry.Value;
                    GenerateUIFromRegisteredData();
                }
            }
        }
        else
        {
            GUILayout.Label("未注册任何数据", EditorStyles.helpBox);
        }

        GUILayout.Space(10);
    }

    /// <summary>
    /// 从注册数据生成 UI 的逻辑 (保持不变)
    /// </summary>
    private void GenerateUIFromRegisteredData()
    {
        LoadExcelData_Data(_selectedType, _currentData);
        Debug.Log($"生成 UI，类型: {_selectedType.Name}, 条目数: {_currentData.Count}");

        绘制表格();
    }


    private List<string>       columnNames = new List<string>();       // 保存表头
    private List<List<string>> rowData     = new List<List<string>>(); // 保存每行数据

    private Vector2 scrollPos;           // 用于纵向滚动视图
    private Vector2 scrollPosHorizontal; // 用于横向滚动视图

    [MenuItem("Tools/Excel Viewer")]
    public static void OpenWindow()
    {
        // 打开自定义窗口
        var window = GetWindow<ExcelViewerWindow>("Excel Viewer");
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("Excel Viewer", EditorStyles.boldLabel);

        // 文件路径输入框和选择按钮
        GUILayout.BeginHorizontal();
        GUILayout.Label("Excel 文件路径:", GUILayout.Width(100));


        GUILayout.EndHorizontal();


        GUILayout.Space(10);
        显示注册数据的按钮();
        导出并在浏览器中查看();
        // 导出到WEBSOCKET();
        // 绘制表格();
    }


    void 导出并在浏览器中查看()
    {
        GUILayout.Space(10);
        GUILayout.Label("导出并在浏览器中查看:", EditorStyles.boldLabel);

        // 增加按钮用于生成 HTML 并在浏览器中打开
        if (GUILayout.Button("生成 HTML 并打开", GUILayout.Width(200)))
        {
            GenerateHTMLFile();
        }
    }

    void 导出到WEBSOCKET()
    {
        GUILayout.Space(10);
        // GUILayout.Label("导出并在浏览器中查看:", EditorStyles.boldLabel);
        if (GUILayout.Button("链接到WebSocket", GUILayout.Width(200)))
        {
            GenerateAndBroadcastHtml();
        }
    }

    void 绘制表格()
    {
        GUILayout.Space(10);
        // 如果有数据则绘制表格
        if (columnNames.Count > 0 && rowData.Count > 0)
        {
            // 绘制表格
            DrawTable();
        }
        else
        {
            GUILayout.Label("未加载任何数据", EditorStyles.centeredGreyMiniLabel);
        }
    }


    private void LoadExcelData_Data(Type _type, IList _inputdata)
    {
        try
        {
            // 使用 ExcelReader 读取数据，假设返回的是 List<NPCdata>

            if (_inputdata.Count == 0)
            {
                Debug.LogWarning("Excel 文件数据为空！");
                return;
            }

            // 提取列名
            columnNames = _type.GetFields().Select(p => p.Name).ToList();

            // 提取行数据
            rowData.Clear();
            foreach (var npc in _inputdata)
            {
                var row = columnNames.Select(column =>
                {
                    var value = _type.GetField(column)?.GetValue(npc)?.ToString();
                    return value ?? string.Empty;
                }).ToList();
                rowData.Add(row);
            }

            Debug.Log("Excel 数据加载完成！");
        }
        catch (Exception e)
        {
            Debug.LogError($"加载数据时出错: {e.Message}");
        }
    }

    private void DrawTable()
    {
        if (columnNames.Count > 0 && rowData.Count > 0)
        {
            // 打开新窗口并传递数据
            TableViewerWindow.Open(columnNames, rowData);
        }
        else
        {
            Debug.LogWarning("无数据可供显示！");
        }
    }
}

 