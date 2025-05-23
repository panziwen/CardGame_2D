namespace ExcleTool
{
    using System;
    using NPOI.XSSF.UserModel; // For .xlsx files
    using NPOI.HSSF.UserModel; // For .xls files
    using UnityEngine;         // Common interface for both formats
    using System;
    using System.Collections;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Threading.Tasks;
    using NPOI.SS.UserModel;

    public static class 调用演示
    {
//     public static void q()
//     {
//         string filePath = @"C:\Users\Administrator\Desktop\NPCData.xlsx"; // 替换为你的文件路径
//         // cee(filePath);
// // return;
//         var npcDataList = ExcelReader.ReadExcelSheet<NPCdata>(filePath).ToList();
//
//         // 遍历并输出每个 NPC 的属性
//         foreach (var npc in npcDataList)
//         {
//             Debug.Log($"Name: {npc.f_Name}, Body Type: {npc.f_body类型}, HP: {npc.f_HP}, ATK: {npc.f_ATK}, DEF: {npc.f_DEF}");
//         }
//     }

        static void cee(string filePath)
        {
            try
            {
                using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    IWorkbook workbook;

                    // 判断文件格式，选择合适的 Workbook 类
                    if (filePath.EndsWith(".xlsx"))
                    {
                        workbook = new XSSFWorkbook(fileStream); // For .xlsx
                    }
                    else if (filePath.EndsWith(".xls"))
                    {
                        workbook = new HSSFWorkbook(fileStream); // For .xls
                    }
                    else
                    {
                        throw new NotSupportedException("Unsupported file format");
                    }

                    // 读取第一个工作表
                    var sheet = workbook.GetSheetAt(0);

                    // 遍历行和列
                    for (int row = 0; row <= sheet.LastRowNum; row++)
                    {
                        var currentRow = sheet.GetRow(row);
                        if (currentRow == null) continue;

                        for (int col = 0; col < currentRow.LastCellNum; col++)
                        {
                            var cell = currentRow.GetCell(col);
                            Console.Write($"{cell?.ToString() ?? "EMPTY"}\t");
                        }

                        Console.WriteLine();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }
    }

    public static class ExcleCenter
    {
        public static DateTime 任务开始时间;

        public static DateTime 任务完成时间;


        // [Button]
        public static void 常规加载()
        {
            任务开始时间 = DateTime.Now;
            PokerData.Initialize__();
            CardPointData.Initialize__();
        }

        private static Task 异步加载全EXCLE()
        {
            // 异步加载全EXCLE().ContinueWith(task => EXCLE异步加载完成());
            任务开始时间 = DateTime.Now;
            Debug.Log($"所有任务开始时间: {任务开始时间:HH:mm:ss.fff}");

            // 创建初始化任务列表
            var initializationTasks = new List<Task>
            {
                PokerData.Initialize__TASK(),
                CardPointData.Initialize__TASK(),
            };
            Task result = null;
            try
            {
                // 等待所有任务完成
                result = Task.WhenAll(initializationTasks);
            }
            catch (Exception ex)
            {
                // 捕获任何一个或多个任务失败的异常
                Debug.LogError($"任务执行时发生了异常：{ex}");
            }

            return result;
        }

        // 管理所有静态表类型及其数据
        private static Dictionary<Type, IList> _registeredData; //= new Dictionary<Type, IList>();

        static ExcleCenter()
        {
            _registeredData = new Dictionary<Type, IList>();
        }

        public static void RegisterData(Type type, IList entities)
        {
            if (entities == null)
            {
                Debug.LogError($"[DataCenter] 数据类型 {type.Name} 的实体列表为空，无法注册！");
                return;
            }

            if (_registeredData.TryAdd(type, entities))
            {
                Debug.Log($"[DataCenter] 数据类型 {type.Name} 已成功注册！");
            }
            else
            {
                _registeredData[type] = entities;
                Debug.LogWarning($"[DataCenter] 数据类型 {type.Name} 已经注册过！");
            }

            Debug.Log(type.Name + $":TASK加载完成时间: {DateTime.Now:HH:mm:ss.fff}");
            ExcelViewerWindow.RegisterData(_registeredData);
        }

        private static string SerializeDataToJson()
        {
            var allData = new List<Dictionary<string, object>>();

            foreach (var type in _registeredData.Keys)
            {
                Debug.Log($"完整的类型名：{type.FullName}");
                Debug.Log($"仅类型名：{type.Name}");

                foreach (var obj in _registeredData[type])
                {
                    var item = new Dictionary<string, object>();
                    // var d    = type.GetProperties();
                    var d = typeof(PokerData).GetProperties();

                    foreach (var prop in d)
                    {
                        item[prop.Name] = prop.GetValue(obj);
                    }

                    allData.Add(item);
                }
            }

            return LitJson.JsonMapper.ToJson(allData);
        }
    }

    public class ExcelReader
    {
        //private static string rootfilePath = @"\\192.168.1.10\LocalNetwork\RundCardData\";
        // private static string rootfilePath = @"C:\Users\Administrator\Desktop\";

        /// <summary>
        /// 读取 Excel 或 CSV 文件中的特定 sheet（类名），并将其解析为对象列表
        /// </summary>
        /// <typeparam name="T">与 sheet 名对应的类</typeparam>
        /// <param name="filePath">文件路径（支持 .csv 和 .xlsx）</param>
        /// <returns>对象列表 List<T></returns>
        public static Task<List<T>> ReadExcelSheet_TASK<T>(string fileNameAndExtension) where T : new()
        {
            var    filePath      = fileNameAndExtension;
            string sheetName     = typeof(T).Name; // 获取类名作为 sheet 名
            string fileExtension = Path.GetExtension(filePath).ToLower();

            if (fileExtension == ".xlsx")
            {
                return ReadXlsxFileAsync<T>(filePath, sheetName); // 使用之前定义的 ReadXlsxFile 方法
            }

            else
            {
                throw new NotSupportedException($"不支持的文件格式: {fileExtension}");
            }
        }

        /// <summary>
        /// 读取 Excel 或 CSV 文件中的特定 sheet（类名），并将其解析为对象列表
        /// </summary>
        /// <typeparam name="T">与 sheet 名对应的类</typeparam>
        /// <param name="filePath">文件路径（支持 .csv 和 .xlsx）</param>
        /// <returns>对象列表 List<T></returns>
        public static List<T> ReadExcelSheet<T>(string fileNameAndExtension) where T : new()
        {
            var    filePath      = fileNameAndExtension;
            string sheetName     = typeof(T).Name; // 获取类名作为 sheet 名
            string fileExtension = Path.GetExtension(filePath).ToLower();

            if (fileExtension == ".xlsx")
            {
                return ReadXlsxFile<T>(filePath, sheetName); // 使用之前定义的 ReadXlsxFile 方法
            }
            // if (fileExtension == ".csv")
            // {
            //     
            //     return ReadCsvFile<T>(filePath);
            // }

            else
            {
                throw new NotSupportedException($"不支持的文件格式: {fileExtension}");
            }
        }

        /// <summary>
        /// 读取 CSV 文件并转换为 T 对象列表
        /// </summary>
        private static List<T> ReadCsvFile<T>(string filePath) where T : new()
        {
            var results    = new List<T>();
            var properties = typeof(T).GetFields(); // 利用反射获取 T 的所有字段

            var lines = File.ReadAllLines(filePath); // 读取文件的所有行
            if (!lines.Any())
            {
                throw new Exception("CSV 文件为空");
            }

            // 提取第一行作为列头
            var headers = ParseCsvLine(lines[0]);

            // 将列头和对象属性建立映射关系
            var columnMapping = new Dictionary<int, string>(); // 列索引到属性名的映射
            for (int col = 0; col < headers.Count; col++)
            {
                columnMapping[col] = headers[col].Trim();
            }

            // 从第二行开始读取数据
            for (int row = 1; row < lines.Length; row++)
            {
                if (string.IsNullOrWhiteSpace(lines[row]))
                    continue;

                var values   = ParseCsvLine(lines[row]);
                var instance = new T();

                for (int col = 0; col < values.Count; col++)
                {
                    if (columnMapping.TryGetValue(col, out string columnName))
                    {
                        // 属性名处理：如果是 "f_" 前缀，则匹配后续的字段名
                        var property = properties.FirstOrDefault(p =>
                                                                     p.Name.Equals(columnName,
                                                                              StringComparison.OrdinalIgnoreCase)
                                                                     || p.Name.Equals("f_" + columnName,
                                                                              StringComparison.OrdinalIgnoreCase));

                        if (property != null)
                        {
                            // 转换类型并设置值
                            var convertedValue = ConvertValue_(values[col], property.FieldType);
                            property.SetValue(instance, convertedValue);
                        }
                    }
                }

                results.Add(instance);
            }

            return results;
        }

        /// <summary>
        /// 解析 CSV 行为列，支持双引号和转义符
        /// </summary>
        private static List<string> ParseCsvLine(string line)
        {
            //todo 单元格的分行文本可能会引起读取问题，需修改
            var  result       = new List<string>();
            var  currentValue = string.Empty;
            bool inQuotes     = false; // 是否在双引号内
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        // 如果当前是双引号，且是转义双引号（下一个字符仍是双引号）
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            currentValue += '"'; // 添加实际双引号
                            i++;                 // 跳过下一个引号
                        }
                        else
                        {
                            inQuotes = false; // 结束双引号模式
                        }
                    }
                    else
                    {
                        currentValue += c; // 添加当前字符
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true; // 进入双引号模式
                    }
                    else if (c == ',')
                    {
                        result.Add(currentValue.Trim());
                        currentValue = string.Empty; // 开始新字段
                    }
                    else
                    {
                        currentValue += c; // 添加当前字符
                    }
                }
            }

            result.Add(currentValue.Trim()); // 添加最后一个字段
            return result;
        }


        public static bool IsExcelFile(string filePath)
        {
            var allowedSignatures = new[]
                { "504B0304", "D0CF11E0" }; // 标准 Excel 文件头：PKZIP (xlsx), Compound Binary (xls)
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(stream))
            {
                var headerBytes   = reader.ReadBytes(4);
                var fileSignature = BitConverter.ToString(headerBytes).Replace("-", "");
                return allowedSignatures.Contains(fileSignature);
            }
        }

        /// <summary>
        /// 根据目标类型转换值
        /// </summary>
        private static object ConvertValue(string value, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
            }

            if (targetType == typeof(int))
            {
                return int.Parse(value);
            }

            if (targetType == typeof(float))
            {
                return float.Parse(value);
            }

            if (targetType == typeof(double))
            {
                return double.Parse(value);
            }

            if (targetType == typeof(bool))
            {
                return bool.Parse(value);
            }

            return value;
        }

        private static object ConvertValue_(string value, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
            }

            if (targetType == typeof(int))
            {
                if (int.TryParse(value, out int result))
                    return result;
                return 0;
            }

            if (targetType == typeof(float))
            {
                if (float.TryParse(value, out float result))
                    return result;
                return 0;
            }

            if (targetType == typeof(double))
            {
                if (double.TryParse(value, out double result))
                    return result;
                return 0;
            }

            if (targetType == typeof(bool))
            {
                if (int.TryParse(value, out int result1))
                {
                    return result1 != 0;
                }

                if (bool.TryParse(value, out bool result))
                    return result;
                return false;
            }

            if (targetType == typeof(List<string>))
            {
                var values = value.自定义Split();
                return values.Where(o => !string.IsNullOrEmpty(o)).ToList();
            }

            if (targetType == typeof(Suits))
            {
                var d = CSharpExpand.EnumToList<Suits>();
                if (value == "-" || string.IsNullOrEmpty(value))
                {
                    return Suits.None;
                }

                return d.FirstOrDefault(o => o.ToString() == value);
            }

            if (targetType == typeof(BuffEnum))
            {
                var d = CSharpExpand.EnumToList<BuffEnum>();
                return d.FirstOrDefault(o => o.ToString() == value);
            }

            if (targetType == typeof(BuffType))
            {
                var d = CSharpExpand.EnumToList<BuffType>();
                return d.FirstOrDefault(o => o.ToString() == value);
            }

            if (targetType == typeof(TriggerTiming))
            {
                var d = CSharpExpand.EnumToList<TriggerTiming>();
                return d.FirstOrDefault(o => o.ToString() == value);
            }

            if (targetType == typeof(CardPoints))
            {
                var d = CSharpExpand.EnumToList<CardPoints>();
                return d.FirstOrDefault(o => o.ToString() == value);
            }


            return value;
        }

        // 使用之前的 ReadXlsxFile 方法解析 .xlsx 文件，将不再重复粘贴
        // 使用之前的 ReadXlsxFile 方法解析 .xlsx 文件，将不再重复粘贴
        /// <summary>
        /// 异步读取 XLSX 文件并转换为对象列表
        /// </summary>
        private static async Task<List<T>> ReadXlsxFileAsync<T>(string filePath, string sheetName) where T : new()
        {
            if (!File.Exists(filePath))
            {
                Debug.LogException(new Exception($"文件未找到: {filePath}"));
                return null;
            }

            if (!IsExcelFile(filePath))
            {
                throw new Exception($"目标文件不是合法的 Excel 文件: {filePath}");
            }

            return await Task.Run(() =>
            {
                var results    = new List<T>();
                var properties = typeof(T).GetFields(); // 利用反射获取 T 的所有字段

                using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    IWorkbook workbook = null;

                    try
                    {
                        if (filePath.EndsWith(".xlsx"))
                        {
                            workbook = new XSSFWorkbook(fileStream); // For .xlsx
                        }
                        else if (filePath.EndsWith(".xls"))
                        {
                            workbook = new HSSFWorkbook(fileStream); // For .xls
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new Exception($"NPOI 解析 Excel 时出现异常: {ex.Message}", ex);
                    }

                    var sheet = workbook.GetSheet(sheetName);
                    if (sheet == null)
                    {
                        throw new Exception($"未在文件中找到名为 \"{sheetName}\" 的 sheet");
                    }

                    // 获取列头行
                    var headers   = new Dictionary<int, string>();
                    var headerRow = sheet.GetRow(0); // 第一行为列头
                    if (headerRow == null)
                    {
                        throw new Exception("表格中找不到有效的列头行。");
                    }

                    for (int col = 0; col < headerRow.LastCellNum; col++)
                    {
                        var cell        = headerRow.GetCell(col);
                        var headerValue = cell?.ToString().Trim();
                        if (!string.IsNullOrEmpty(headerValue))
                        {
                            headers[col] = headerValue;
                        }
                    }

                    // 从第二行开始读取数据
                    for (int rowIndex = 1; rowIndex <= sheet.LastRowNum; rowIndex++)
                    {
                        var row = sheet.GetRow(rowIndex);
                        if (row == null) continue; // 跳过空行

                        var  instance   = new T();
                        bool isEmptyRow = true;

                        for (int col = 0; col < row.LastCellNum; col++)
                        {
                            if (headers.TryGetValue(col, out string columnName))
                            {
                                var property = properties.FirstOrDefault(p =>
                                                                             p.Name.Equals(columnName,
                                                                                      StringComparison
                                                                                          .OrdinalIgnoreCase) ||
                                                                             p.Name.Equals("f_" + columnName,
                                                                                      StringComparison
                                                                                          .OrdinalIgnoreCase));

                                if (property != null)
                                {
                                    var    cell      = row.GetCell(col);
                                    string cellValue = string.Empty;
                                    switch (cell?.CellType)
                                    {
                                        case CellType.String:
                                            cellValue = cell.StringCellValue?.Trim();
                                            break;
                                        case CellType.Formula:
                                            if (cell.CachedFormulaResultType == CellType.String)
                                            {
                                                cellValue = cell.StringCellValue?.Trim();
                                            }
                                            else
                                            {
                                                cellValue = cell?.ToString()?.Trim();
                                            }

                                            break;
                                        default:
                                            cellValue = cell?.ToString()?.Trim();
                                            break;
                                    }

                                    if (!string.IsNullOrWhiteSpace(cellValue))
                                    {
                                        isEmptyRow = false;
                                        var convertedValue = ConvertValue_(cellValue, property.FieldType);
                                        property.SetValue(instance, convertedValue);
                                    }
                                }
                            }
                        }

                        if (!isEmptyRow)
                        {
                            results.Add(instance);
                        }
                    }
                }

                return results;
            });
        }

        /// <summary>
        /// 读取 XLSX 文件并转换为对象列表
        /// </summary>
        private static List<T> ReadXlsxFile<T>(string filePath, string sheetName) where T : new()
        {
            if (!File.Exists(filePath))
            {
                Debug.LogException(new Exception($"文件未找到: {filePath}"));
                return null;
                //throw new FileNotFoundException($"文件未找到: {filePath}");
            }

            if (!IsExcelFile(filePath))
            {
                throw new Exception($"目标文件不是合法的 Excel 文件: {filePath}");
            }

            var results    = new List<T>();
            var properties = typeof(T).GetFields(); // 利用反射获取 T 的所有字段

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                IWorkbook workbook = null;

                try
                {
                    if (filePath.EndsWith(".xlsx"))
                    {
                        workbook = new XSSFWorkbook(fileStream); // For .xlsx
                    }
                    else if (filePath.EndsWith(".xls"))
                    {
                        workbook = new HSSFWorkbook(fileStream); // For .xls
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"NPOI 解析 Excel 时出现异常: {ex.Message}", ex);
                }

                var sheet = workbook.GetSheet(sheetName);
                if (sheet == null)
                {
                    throw new Exception($"未在文件中找到名为 \"{sheetName}\" 的 sheet");
                }

                // 获取列头行
                var headers   = new Dictionary<int, string>();
                var headerRow = sheet.GetRow(0); // 第一行为列头
                if (headerRow == null)
                {
                    throw new Exception("表格中找不到有效的列头行。");
                }

                for (int col = 0; col < headerRow.LastCellNum; col++)
                {
                    var cell        = headerRow.GetCell(col);
                    var headerValue = cell?.ToString().Trim();
                    if (!string.IsNullOrEmpty(headerValue))
                    {
                        headers[col] = headerValue;
                    }
                }

                // 从第二行开始读取数据
                for (int rowIndex = 1; rowIndex <= sheet.LastRowNum; rowIndex++)
                {
                    var row = sheet.GetRow(rowIndex);
                    if (row == null) continue; // 跳过空行

                    var  instance   = new T();
                    bool isEmptyRow = true;

                    for (int col = 0; col < row.LastCellNum; col++)
                    {
                        if (headers.TryGetValue(col, out string columnName))
                        {
                            var property = properties.FirstOrDefault(p =>
                                                                         p.Name.Equals(columnName,
                                                                                  StringComparison.OrdinalIgnoreCase) ||
                                                                         p.Name.Equals("f_" + columnName,
                                                                                  StringComparison.OrdinalIgnoreCase));

                            if (property != null)
                            {
                                var    cell      = row.GetCell(col);
                                string cellValue = string.Empty;
                                switch (cell?.CellType)
                                {
                                    case CellType.String:
                                        cellValue = cell.StringCellValue?.Trim();
                                        break;
                                    case CellType.Formula:
                                        if (cell.CachedFormulaResultType == CellType.String)
                                        {
                                            cellValue = cell.StringCellValue?.Trim();
                                        }
                                        else
                                        {
                                            cellValue = cell?.ToString()?.Trim();
                                        }

                                        break;
                                    default:
                                        cellValue = cell?.ToString()?.Trim();
                                        break;
                                }

                                if (!string.IsNullOrWhiteSpace(cellValue))
                                {
                                    isEmptyRow = false;
                                    var convertedValue = ConvertValue_(cellValue, property.FieldType);
                                    property.SetValue(instance, convertedValue);
                                }
                            }
                        }
                    }

                    if (!isEmptyRow)
                    {
                        results.Add(instance);
                    }
                }
            }

            return results;
        }

        // 缓存字段信息，减少反射开销
        private static readonly ConcurrentDictionary<Type, FieldInfo[]> FieldCache = new();


        // /// <summary>
        // /// 并行读取多个 XLSX 文件并转换为不同类型的对象列表
        // /// </summary>
        // public static Dictionary<string, object> ReadMultipleXlsxFilesWithDifferentClasses(
        //     Dictionary<string, Type> fileTypeMap)
        // {
        //     var results = new ConcurrentDictionary<string, object>();
        //
        //     Parallel.ForEach(fileTypeMap, kvp =>
        //     {
        //         string filePath   = kvp.Key;
        //         Type   targetType = kvp.Value;
        //
        //         ReadSingleXlsxFile<T>(filePath);
        //         // 动态调用 ReadSingleXlsxFile<T> 方法
        //         var method = typeof(ExcelReader).GetMethod(nameof(ReadSingleXlsxFile),
        //                                                    BindingFlags.NonPublic | BindingFlags.Static);
        //         var genericMethod = method.MakeGenericMethod(targetType);
        //
        //         var data = genericMethod.Invoke(null, new object[] { filePath, kvp.Value });
        //
        //         results.TryAdd(filePath, data);
        //     });
        //
        //     return results.ToDictionary(k => k.Key, v => v.Value);
        // }
        /// <summary>
        /// 并行读取多个 XLSX 文件并转换为对象列表
        /// </summary>
        public static List<T> ReadMultipleXlsxFiles<T>(IEnumerable<string> filePaths) where T : new()
        {
            var results = new ConcurrentBag<T>();

            // 并行处理每个文件
            Parallel.ForEach(filePaths, filePath =>
            {
                var list = ReadSingleXlsxFile<T>(filePath);
                if (list != null)
                {
                    foreach (var item in list)
                    {
                        results.Add(item);
                    }
                }
            });

            return results.ToList();
        }

        /// <summary>
        /// 读取单个 XLSX 文件并转换为对象列表
        /// </summary>
        public static List<T> ReadSingleXlsxFile<T>(string filePath) where T : new()
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine($"文件未找到: {filePath}");
                return null;
            }

            string sheetName  = typeof(T).Name; // 获取类名作为 sheet 名
            var    results    = new List<T>();
            var    properties = GetCachedFields(typeof(T));

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                IWorkbook workbook = new XSSFWorkbook(fileStream); // 仅支持 .xlsx
                var       sheet    = workbook.GetSheet(sheetName);
                if (sheet == null)
                {
                    Console.WriteLine($"未在文件中找到名为 \"{sheetName}\" 的 sheet");
                    return null;
                }

                // 读取表头
                var headers = GetHeaders(sheet);

                // 读取数据
                for (int rowIndex = 1; rowIndex <= sheet.LastRowNum; rowIndex++)
                {
                    var row = sheet.GetRow(rowIndex);
                    if (row == null) continue;

                    var  instance   = new T();
                    bool isEmptyRow = true;

                    for (int col = 0; col < row.LastCellNum; col++)
                    {
                        if (headers.TryGetValue(col, out string columnName))
                        {
                            var property = properties.FirstOrDefault(p =>
                                                                         p.Name.Equals(columnName,
                                                                                  StringComparison.OrdinalIgnoreCase) ||
                                                                         p.Name.Equals("f_" + columnName,
                                                                                  StringComparison.OrdinalIgnoreCase));

                            if (property != null)
                            {
                                var cell      = row.GetCell(col);
                                var cellValue = GetCellValue(cell);

                                if (!string.IsNullOrWhiteSpace(cellValue))
                                {
                                    isEmptyRow = false;
                                    var convertedValue = ConvertValue_(cellValue, property.FieldType);
                                    property.SetValue(instance, convertedValue);
                                }
                            }
                        }
                    }

                    if (!isEmptyRow)
                    {
                        results.Add(instance);
                    }
                }
            }

            return results;
        }


        /// <summary>
        /// 获取表头映射
        /// </summary>
        private static Dictionary<int, string> GetHeaders(ISheet sheet)
        {
            var headers   = new Dictionary<int, string>();
            var headerRow = sheet.GetRow(0); // 第一行为表头
            if (headerRow != null)
            {
                for (int col = 0; col < headerRow.LastCellNum; col++)
                {
                    var cell        = headerRow.GetCell(col);
                    var headerValue = cell?.ToString().Trim();
                    if (!string.IsNullOrEmpty(headerValue))
                    {
                        headers[col] = headerValue;
                    }
                }
            }

            return headers;
        }

        /// <summary>
        /// 缓存字段信息
        /// </summary>
        private static FieldInfo[] GetCachedFields(Type type)
        {
            return FieldCache.GetOrAdd(type, t => t.GetFields());
        }

        /// <summary>
        /// 获取单元格值
        /// </summary>
        private static string GetCellValue(ICell cell)
        {
            if (cell == null) return string.Empty;

            return cell.CellType switch
            {
                CellType.String  => cell.StringCellValue?.Trim(),
                CellType.Numeric => cell.NumericCellValue.ToString(),
                CellType.Boolean => cell.BooleanCellValue.ToString(),
                CellType.Formula => cell.CachedFormulaResultType == CellType.String
                                        ? cell.StringCellValue?.Trim()
                                        : cell.ToString()?.Trim(),
                _ => cell.ToString()?.Trim(),
            };
        }
    }
}