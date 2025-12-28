using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;

namespace SqliteDecrypter
{
    public class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("SQLite 数据库密码管理工具");
                Console.WriteLine("============================");
                Console.WriteLine();

                // 检查是否提供了命令参数
                if (args.Length < 2)
                {
                    ShowUsage();
                    return;
                }

                string command = args[0].ToLower();
                string dbFile = args[1];

                // 检查源文件是否存在
                if (!File.Exists(dbFile))
                {
                    Console.WriteLine($"错误: 找不到数据库文件 {dbFile}");
                    return;
                }

                // 根据命令执行相应操作
                switch (command)
                {
                    case "add":
                        AddPassword(dbFile);
                        break;
                    case "update":
                        UpdatePassword(dbFile);
                        break;
                    case "delete":
                        DeletePassword(dbFile);
                        break;
                    default:
                        Console.WriteLine($"错误: 未知的命令 '{command}'");
                        Console.WriteLine();
                        ShowUsage();
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"错误: {ex.Message}");
                Console.WriteLine($"详细信息: {ex}");
            }

            Console.WriteLine();
        }

        static void ShowUsage()
        {
            Console.WriteLine("使用方法:");
            Console.WriteLine("  增加密码: SqliteDecrypter.exe add <数据库文件>");
            Console.WriteLine("  修改密码: SqliteDecrypter.exe update <数据库文件>");
            Console.WriteLine("  删除密码: SqliteDecrypter.exe delete <数据库文件>");
            Console.WriteLine();
            Console.WriteLine("示例:");
            Console.WriteLine("  SqliteDecrypter.exe add C:\\path\\to\\database.db3");
            Console.WriteLine("  SqliteDecrypter.exe update C:\\path\\to\\database.db3");
            Console.WriteLine("  SqliteDecrypter.exe delete C:\\path\\to\\database.db3");
        }

        /// <summary>
        /// 增加密码
        /// </summary>
        static void AddPassword(string dbFile)
        {
            Console.WriteLine($"操作: 增加密码");
            Console.WriteLine($"数据库: {dbFile}");
            Console.WriteLine();

            // 检查数据库是否已有密码
            if (HasPassword(dbFile))
            {
                Console.WriteLine("错误: 该数据库已经设置了密码，无法再次添加密码。");
                Console.WriteLine("如需修改密码，请使用 'update' 命令。");
                return;
            }

            // 引导用户输入两次新密码
            string newPassword = GetPassword("请输入新密码: ");
            string confirmPassword = GetPassword("请再次输入新密码: ");

            if (newPassword != confirmPassword)
            {
                Console.WriteLine("错误: 两次输入的密码不一致，操作已取消。");
                return;
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                Console.WriteLine("错误: 密码不能为空，操作已取消。");
                return;
            }

            // 创建加密后的新文件
            string newDbFile = GetNewDbFileName(dbFile, "encrypted");
            Console.WriteLine();
            Console.WriteLine($"正在创建加密数据库...");

            if (EncryptDatabase(dbFile, newDbFile, newPassword))
            {
                Console.WriteLine($"✓ 成功! 加密后的数据库已保存到: {newDbFile}");
                Console.WriteLine("提示: 原数据库文件未修改，请验证新文件后手动删除原文件。");
            }
        }

        /// <summary>
        /// 修改密码
        /// </summary>
        static void UpdatePassword(string dbFile)
        {
            Console.WriteLine($"操作: 修改密码");
            Console.WriteLine($"数据库: {dbFile}");
            Console.WriteLine();

            string? oldPassword = null;

            // 检查数据库是否已有密码
            if (HasPassword(dbFile))
            {
                // 引导用户输入老密码
                oldPassword = GetPassword("请输入当前密码: ");

                // 验证老密码是否正确
                if (!TestPassword(dbFile, oldPassword))
                {
                    Console.WriteLine("错误: 当前密码不正确，操作已取消。");
                    return;
                }
                Console.WriteLine("✓ 密码验证成功");
            }
            else
            {
                Console.WriteLine("提示: 当前数据库没有密码，将直接设置新密码。");
            }

            // 引导用户输入两次新密码
            Console.WriteLine();
            string newPassword = GetPassword("请输入新密码: ");
            string confirmPassword = GetPassword("请再次输入新密码: ");

            if (newPassword != confirmPassword)
            {
                Console.WriteLine("错误: 两次输入的密码不一致，操作已取消。");
                return;
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                Console.WriteLine("错误: 密码不能为空，操作已取消。");
                return;
            }

            // 创建加密后的新文件
            string newDbFile = GetNewDbFileName(dbFile, "encrypted");
            Console.WriteLine();
            Console.WriteLine($"正在创建加密数据库...");

            if (EncryptDatabase(dbFile, newDbFile, newPassword, oldPassword))
            {
                Console.WriteLine($"✓ 成功! 新的加密数据库已保存到: {newDbFile}");
                Console.WriteLine("提示: 原数据库文件未修改，请验证新文件后手动删除原文件。");
            }
        }

        /// <summary>
        /// 删除密码
        /// </summary>
        static void DeletePassword(string dbFile)
        {
            Console.WriteLine($"操作: 删除密码");
            Console.WriteLine($"数据库: {dbFile}");
            Console.WriteLine();

            // 检查数据库是否已有密码
            if (!HasPassword(dbFile))
            {
                Console.WriteLine("错误: 该数据库没有设置密码，无需删除。");
                return;
            }

            // 引导用户输入老密码
            string oldPassword = GetPassword("请输入当前密码: ");

            // 验证老密码是否正确
            if (!TestPassword(dbFile, oldPassword))
            {
                Console.WriteLine("错误: 当前密码不正确，操作已取消。");
                return;
            }

            Console.WriteLine("✓ 密码验证成功");

            // 创建未加密的新文件
            string newDbFile = GetNewDbFileName(dbFile, "decrypted");
            Console.WriteLine();
            Console.WriteLine($"正在创建未加密数据库...");

            if (DecryptDatabase(dbFile, newDbFile, oldPassword))
            {
                Console.WriteLine($"✓ 成功! 未加密的数据库已保存到: {newDbFile}");
                Console.WriteLine("提示: 原数据库文件未修改，请验证新文件后手动删除原文件。");
            }
        }

        /// <summary>
        /// 检查数据库是否已设置密码
        /// </summary>
        public static bool HasPassword(string dbFile)
        {
            try
            {
                // 尝试不使用密码连接数据库
                SQLiteConnectionStringBuilder connStr = new SQLiteConnectionStringBuilder();
                connStr.DataSource = dbFile;

                using (SQLiteConnection conn = new SQLiteConnection(connStr.ToString()))
                {
                    conn.Open();
                    // 重要: 执行一个简单的查询来真正验证数据库是否可访问
                    // 因为 Open() 可能不会立即检测到加密
                    string query = "SELECT COUNT(*) FROM sqlite_master";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.ExecuteScalar();
                    }
                    // 如果能成功打开并查询，说明没有密码
                    return false;
                }
            }
            catch (SQLiteException ex)
            {
                // 如果收到 "file is encrypted or is not a database" 错误，说明有密码
                string msg = ex.Message.ToLower();
                if (msg.Contains("encrypted") ||
                    msg.Contains("not a database") ||
                    msg.Contains("database is malformed") ||
                    msg.Contains("file is encrypted"))
                {
                    return true;
                }
                // 对于其他 SQLiteException，也认为可能有密码（更安全的做法）
                return true;
            }
            catch
            {
                // 其他异常也认为可能有密码
                return true;
            }
        }

        /// <summary>
        /// 测试密码是否正确
        /// </summary>
        public static bool TestPassword(string dbFile, string password)
        {
            try
            {
                SQLiteConnectionStringBuilder connStr = new SQLiteConnectionStringBuilder();
                connStr.DataSource = dbFile;
                connStr.Password = password;

                using (SQLiteConnection conn = new SQLiteConnection(connStr.ToString()))
                {
                    conn.Open();
                    // 执行一个简单的查询来真正验证密码是否正确
                    string query = "SELECT COUNT(*) FROM sqlite_master";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.ExecuteScalar();
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 加密数据库（为未加密数据库添加密码，或为已有密码的数据库修改密码）
        /// </summary>
        public static bool EncryptDatabase(string sourceDb, string targetDb, string newPassword, string? oldPassword = null, bool silent = false)
        {
            var startTime = DateTime.Now;

            try
            {
                // 连接源数据库
                SQLiteConnectionStringBuilder sourceConnStr = new SQLiteConnectionStringBuilder();
                sourceConnStr.DataSource = sourceDb;
                if (oldPassword != null)
                {
                    sourceConnStr.Password = oldPassword;
                }

                using (SQLiteConnection sourceConn = new SQLiteConnection(sourceConnStr.ToString()))
                {
                    sourceConn.Open();
                    if (!silent) Console.WriteLine("✓ 已连接到源数据库");

                    // 显示数据库信息
                    if (!silent) ShowDatabaseInfo(sourceConn);

                    // 如果目标文件已存在，删除它
                    if (File.Exists(targetDb))
                    {
                        File.Delete(targetDb);
                    }

                    // 连接目标数据库（使用新密码）
                    SQLiteConnectionStringBuilder targetConnStr = new SQLiteConnectionStringBuilder();
                    targetConnStr.DataSource = targetDb;
                    targetConnStr.Password = newPassword;

                    using (SQLiteConnection targetConn = new SQLiteConnection(targetConnStr.ToString()))
                    {
                        targetConn.Open();

                        // 使用 SQLite Backup API 复制数据库
                        sourceConn.BackupDatabase(targetConn, "main", "main", -1, null, 0);

                        if (!silent) Console.WriteLine("✓ 数据库复制并加密完成");
                    }
                }

                var duration = DateTime.Now - startTime;
                if (!silent) Console.WriteLine($"⏱️  耗时: {duration.TotalSeconds:F2} 秒");

                // 验证新数据库
                if (!silent) VerifyEncryptedDatabase(targetDb, newPassword);

                return true;
            }
            catch (Exception ex)
            {
                if (!silent) Console.WriteLine($"❌ 加密失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 解密数据库（移除密码）
        /// </summary>
        public static bool DecryptDatabase(string sourceDb, string targetDb, string password, bool silent = false)
        {
            var startTime = DateTime.Now;

            try
            {
                // 连接加密的源数据库
                SQLiteConnectionStringBuilder sourceConnStr = new SQLiteConnectionStringBuilder();
                sourceConnStr.DataSource = sourceDb;
                sourceConnStr.Password = password;

                using (SQLiteConnection sourceConn = new SQLiteConnection(sourceConnStr.ToString()))
                {
                    sourceConn.Open();
                    if (!silent) Console.WriteLine("✓ 已连接到源数据库");

                    // 显示数据库信息
                    if (!silent) ShowDatabaseInfo(sourceConn);

                    // 如果目标文件已存在，删除它
                    if (File.Exists(targetDb))
                    {
                        File.Delete(targetDb);
                    }

                    // 连接目标数据库（不设置密码）
                    SQLiteConnectionStringBuilder targetConnStr = new SQLiteConnectionStringBuilder();
                    targetConnStr.DataSource = targetDb;

                    using (SQLiteConnection targetConn = new SQLiteConnection(targetConnStr.ToString()))
                    {
                        targetConn.Open();

                        // 使用 SQLite Backup API 复制数据库
                        sourceConn.BackupDatabase(targetConn, "main", "main", -1, null, 0);

                        if (!silent) Console.WriteLine("✓ 数据库复制并解密完成");
                    }
                }

                var duration = DateTime.Now - startTime;
                if (!silent) Console.WriteLine($"⏱️  耗时: {duration.TotalSeconds:F2} 秒");

                // 验证新数据库
                if (!silent) VerifyDecryptedDatabase(targetDb);

                return true;
            }
            catch (Exception ex)
            {
                if (!silent) Console.WriteLine($"❌ 解密失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 显示数据库信息
        /// </summary>
        static void ShowDatabaseInfo(SQLiteConnection conn)
        {
            try
            {
                // 查询数据库中表的个数
                string query = "SELECT COUNT(*) FROM sqlite_master WHERE type='table'";
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    int tableCount = Convert.ToInt32(cmd.ExecuteScalar());
                    Console.WriteLine($"✓ 数据库中表的个数: {tableCount}");
                }

                // 查询并显示所有表的名称
                string tableQuery = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name";
                using (SQLiteCommand cmd = new SQLiteCommand(tableQuery, conn))
                {
                    using (SQLiteDataReader reader = cmd.ExecuteReader())
                    {
                        Console.WriteLine("✓ 数据库中的表列表:");
                        int index = 1;
                        while (reader.Read())
                        {
                            string tableName = reader.GetString(0);
                            Console.WriteLine($"  {index}. {tableName}");
                            index++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"查询表信息时出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 验证加密后的数据库
        /// </summary>
        static void VerifyEncryptedDatabase(string dbPath, string password)
        {
            Console.WriteLine("验证加密后的数据库...");

            // 测试使用正确密码能否打开
            SQLiteConnectionStringBuilder connStr = new SQLiteConnectionStringBuilder();
            connStr.DataSource = dbPath;
            connStr.Password = password;

            using (SQLiteConnection conn = new SQLiteConnection(connStr.ToString()))
            {
                conn.Open();
                Console.WriteLine("✓ 使用新密码成功连接到数据库");

                // 验证表是否存在
                string query = "SELECT COUNT(*) FROM sqlite_master WHERE type='table'";
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    int tableCount = Convert.ToInt32(cmd.ExecuteScalar());
                    Console.WriteLine($"✓ 加密后数据库包含 {tableCount} 个表");
                }
            }

            // 测试不使用密码能否打开（应该失败）
            try
            {
                SQLiteConnectionStringBuilder connStrNoPassword = new SQLiteConnectionStringBuilder();
                connStrNoPassword.DataSource = dbPath;

                using (SQLiteConnection conn = new SQLiteConnection(connStrNoPassword.ToString()))
                {
                    conn.Open();
                    Console.WriteLine("⚠️  警告: 数据库可以在不提供密码的情况下打开，加密可能失败！");
                }
            }
            catch (SQLiteException)
            {
                Console.WriteLine("✓ 数据库已正确加密（需要密码才能打开）");
            }

            Console.WriteLine("✓ 验证完成！");
        }

        /// <summary>
        /// 验证解密后的数据库
        /// </summary>
        static void VerifyDecryptedDatabase(string dbPath)
        {
            Console.WriteLine("验证解密后的数据库...");

            SQLiteConnectionStringBuilder connStr = new SQLiteConnectionStringBuilder();
            connStr.DataSource = dbPath;

            using (SQLiteConnection conn = new SQLiteConnection(connStr.ToString()))
            {
                conn.Open();
                Console.WriteLine("✓ 可以成功连接到解密后的数据库（无需密码）");

                // 验证表是否存在
                string query = "SELECT COUNT(*) FROM sqlite_master WHERE type='table'";
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    int tableCount = Convert.ToInt32(cmd.ExecuteScalar());
                    Console.WriteLine($"✓ 解密后数据库包含 {tableCount} 个表");
                }
            }

            Console.WriteLine("✓ 验证完成！数据库已成功转换为标准 SQLite 格式。");
        }

        /// <summary>
        /// 生成新的数据库文件名
        /// </summary>
        static string GetNewDbFileName(string originalFile, string suffix)
        {
            string? directory = Path.GetDirectoryName(originalFile);
            string fileNameWithoutExt = Path.GetFileNameWithoutExtension(originalFile);
            string extension = Path.GetExtension(originalFile);

            // 生成新文件名：原文件名_suffix.扩展名
            string newFileName = $"{fileNameWithoutExt}_{suffix}{extension}";
            string newPath = directory != null ? Path.Combine(directory, newFileName) : newFileName;

            // 如果文件已存在，添加数字后缀
            int counter = 1;
            while (File.Exists(newPath))
            {
                newFileName = $"{fileNameWithoutExt}_{suffix}{counter}{extension}";
                newPath = Path.Combine(directory, newFileName);
                counter++;
            }

            return newPath;
        }

        /// <summary>
        /// 获取用户输入的密码（不显示在控制台）
        /// </summary>
        static string GetPassword(string prompt)
        {
            Console.Write(prompt);
            string password = string.Empty;

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }
                }
                else
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
            }

            return password;
        }
    }
}
