using Microsoft.Data.Sqlite;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Conv_TF_UI.Class
{
    public sealed class ErrorHistoryRecord
    {
        public string Content_ { get; set; }
        public string Time { get; set; }
    }

    public sealed class BoxLogRecord
    {
        public string BoxID { get; set; }
        public string Time { get; set; }
        public string Date { get; set; }
    }

    /// <summary>
    /// Lưu toàn bộ dữ liệu cục bộ vào SQLite tại %LOCALAPPDATA%\\Conv_TF_UI\\conv_tf_ui.db.
    /// Lần chạy đầu tiên tự import các file cũ (scnn.ini, List_Error.ini, History.json, BoxC1.log, BoxC2.log).
    /// </summary>
    public static class AppDatabase
    {
        private const string AppFolderName = "Conv_TF_UI";
        private const string DatabaseFileName = "conv_tf_ui.db";
        private const int ErrorHistoryRetentionDays = 30;
        private const string HistoryTimeFormat = "dd/MM/yyyy HH:mm:ss";

        private static readonly object DbLock = new object();
        private static volatile bool _initialized;
        private static string _databasePath;
        private static SqliteConnection _connection;
        private static Dictionary<int, string> _errorCatalog;

        // Danh mục lỗi PLC D100 mặc định, dùng khi chưa có file List_Error.ini cũ.
        private static readonly string[] DefaultErrorCatalog =
        {
            "Lỗi xy lanh kẹp thùng cụm cấp 1",
            "Lỗi xy lanh kẹp thùng cụm cấp 2",
            "Lỗi xy lanh nâng hạ kẹp thùng 1",
            "Lỗi xy lanh nâng hạ kẹp thùng 2",
            "Lỗi xy lanh nâng hạ thùng 1",
            "Lỗi xy lanh nâng hạ thùng 2",
            "Lỗi xy lanh nâng hạ cụm tay hút 1",
            "Lỗi xy lanh nâng hạ cụm tay hút 2",
            "Lỗi xy lanh nâng hạ tấm 1",
            "Lỗi xy lanh nâng hạ tấm 2",
            "Lỗi trục quay hút cụm 1",
            "Lỗi trục quay hút cụm 2",
            "Lỗi cảm biến cuối băng tải finish",
            "Lỗi nút dừng khẩn EMG trên tủ màn hình",
            "Lỗi nút dừng khẩn EMG trên hộp nút nhấn 1",
            "Lỗi nút dừng khẩn EMG trên hộp nút nhấn 2",
            "Lỗi không hút được tấm cụm 1",
            "Lỗi không hút được tấm cụm 2",
            "Lỗi thùng không có tấm cụm 1",
            "Lỗi thùng không có tấm cụm 2",
            "Cảm biến chưa bắt được vật trên cụm cấp 1",
            "Cảm biến chưa bắt được vật trên cụm cấp 2",
            "Cảnh báo đã đầy 2 thùng hàng",
            "Cảnh báo xy lanh nâng hạ hút 1 chưa về vị trí sẵn sàng",
            "Cảnh báo xy lanh nâng hạ hút 2 chưa về vị trí sẵn sàng",
            "Lỗi chạm cảm biến vùng cụm 1",
            "Lỗi chạm cảm biến vùng cụm 2"
        };

        /// <summary>Phát ra (trên thread gọi AddErrorHistory) khi có bản ghi lịch sử lỗi mới.</summary>
        public static event Action ErrorHistoryChanged;

        public static string DataDirectory
        {
            get
            {
                string overrideDir = Environment.GetEnvironmentVariable("CONV_TF_UI_DATA_DIR");
                if (!string.IsNullOrWhiteSpace(overrideDir))
                {
                    return Path.GetFullPath(overrideDir);
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppFolderName);
            }
        }

        public static string DatabasePath
        {
            get
            {
                EnsureInitialized();
                return _databasePath;
            }
        }

        public static void Initialize()
        {
            EnsureInitialized();
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            lock (DbLock)
            {
                if (_initialized)
                {
                    return;
                }

                string directory = DataDirectory;
                Directory.CreateDirectory(directory);
                _databasePath = Path.Combine(directory, DatabaseFileName);

                _connection = OpenConnection();
                using (SqliteCommand pragma = _connection.CreateCommand())
                {
                    pragma.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;";
                    pragma.ExecuteNonQuery();
                }

                CreateSchema(_connection);
                ImportLegacyFiles(_connection);
                SeedDefaultErrorCatalog(_connection);
                PurgeExpiredErrorHistory(_connection);
                _initialized = true;
            }
        }

        private static SqliteConnection OpenConnection()
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = _databasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true,
                DefaultTimeout = 5
            };

            var connection = new SqliteConnection(builder.ToString());
            connection.Open();

            using (SqliteCommand pragma = connection.CreateCommand())
            {
                pragma.CommandText = "PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON;";
                pragma.ExecuteNonQuery();
            }

            return connection;
        }

        private static void CreateSchema(SqliteConnection connection)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = @"
CREATE TABLE IF NOT EXISTS settings (
    setting_key TEXT PRIMARY KEY NOT NULL,
    setting_value TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS error_catalog (
    id INTEGER PRIMARY KEY NOT NULL,
    content TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS error_history (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    content TEXT NOT NULL,
    log_time TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS box_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    line_no INTEGER NOT NULL CHECK (line_no IN (1, 2)),
    box_id TEXT NOT NULL,
    log_time TEXT NOT NULL,
    log_date TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_box_logs_line_date
    ON box_logs (line_no, log_date);

CREATE TABLE IF NOT EXISTS meta (
    meta_key TEXT PRIMARY KEY NOT NULL,
    meta_value TEXT NOT NULL
);";
            command.ExecuteNonQuery();
        }

        private static void ImportLegacyFiles(SqliteConnection connection)
        {
            ImportLegacySettings(connection);
            ImportLegacyErrorCatalog(connection);
            ImportLegacyErrorHistory(connection);
            ImportLegacyBoxLogs(connection, 1, "BoxC1.log", "legacy_box1_imported_v1");
            ImportLegacyBoxLogs(connection, 2, "BoxC2.log", "legacy_box2_imported_v1");
        }

        private static void ImportLegacySettings(SqliteConnection connection)
        {
            const string marker = "legacy_scnn_imported_v1";
            if (HasMeta(connection, marker))
            {
                return;
            }

            try
            {
                string path = FindLegacyFile("scnn.ini");
                if (path != null)
                {
                    string text = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        JObject obj = JObject.Parse(text);
                        var settings = new Dictionary<string, string>(StringComparer.Ordinal);
                        foreach (JProperty property in obj.Properties())
                        {
                            settings[property.Name] = property.Value.Type == JTokenType.Null
                                ? string.Empty
                                : property.Value.ToString();
                        }

                        if (settings.Count > 0)
                        {
                            SaveSettings(connection, null, settings);
                        }
                    }
                }
            }
            catch
            {
                // File cũ lỗi/không đọc được: bỏ qua, app vẫn dùng DB mới.
            }

            SetMeta(connection, marker);
        }

        private static void ImportLegacyErrorCatalog(SqliteConnection connection)
        {
            const string marker = "legacy_error_catalog_imported_v1";
            if (HasMeta(connection, marker))
            {
                return;
            }

            try
            {
                string path = FindLegacyFile("List_Error.ini");
                if (path != null)
                {
                    string text = File.ReadAllText(path);
                    string[] lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    using SqliteTransaction transaction = connection.BeginTransaction();
                    using SqliteCommand command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = "INSERT OR REPLACE INTO error_catalog (id, content) VALUES ($id, $content);";
                    SqliteParameter idParameter = command.Parameters.Add("$id", SqliteType.Integer);
                    SqliteParameter contentParameter = command.Parameters.Add("$content", SqliteType.Text);

                    int id = 1;
                    foreach (string rawLine in lines)
                    {
                        idParameter.Value = id;
                        contentParameter.Value = rawLine.TrimEnd('\r');
                        command.ExecuteNonQuery();
                        id++;
                    }

                    transaction.Commit();
                }
            }
            catch
            {
                // Bỏ qua file cũ lỗi.
            }

            SetMeta(connection, marker);
        }

        private static void ImportLegacyErrorHistory(SqliteConnection connection)
        {
            const string marker = "legacy_error_history_imported_v1";
            if (HasMeta(connection, marker))
            {
                return;
            }

            try
            {
                string path = FindLegacyFile("History.json");
                if (path != null)
                {
                    string text = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        JArray array = JArray.Parse(text);
                        using SqliteTransaction transaction = connection.BeginTransaction();
                        using SqliteCommand command = connection.CreateCommand();
                        command.Transaction = transaction;
                        command.CommandText = "INSERT INTO error_history (content, log_time) VALUES ($content, $time);";
                        SqliteParameter contentParameter = command.Parameters.Add("$content", SqliteType.Text);
                        SqliteParameter timeParameter = command.Parameters.Add("$time", SqliteType.Text);

                        foreach (JToken token in array)
                        {
                            var obj = token as JObject;
                            contentParameter.Value = (string)obj?["Content_"] ?? string.Empty;
                            timeParameter.Value = (string)obj?["Time"] ?? string.Empty;
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                }
            }
            catch
            {
                // Bỏ qua file cũ lỗi.
            }

            SetMeta(connection, marker);
        }

        private static void ImportLegacyBoxLogs(SqliteConnection connection, int lineNo, string fileName, string marker)
        {
            if (HasMeta(connection, marker))
            {
                return;
            }

            try
            {
                string path = FindLegacyFile(fileName);
                if (path != null)
                {
                    string text = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        JArray array = JArray.Parse(text);
                        using SqliteTransaction transaction = connection.BeginTransaction();
                        using SqliteCommand command = connection.CreateCommand();
                        command.Transaction = transaction;
                        command.CommandText = @"
INSERT INTO box_logs (line_no, box_id, log_time, log_date)
VALUES ($line, $box_id, $time, $date);";
                        SqliteParameter lineParameter = command.Parameters.Add("$line", SqliteType.Integer);
                        SqliteParameter boxParameter = command.Parameters.Add("$box_id", SqliteType.Text);
                        SqliteParameter timeParameter = command.Parameters.Add("$time", SqliteType.Text);
                        SqliteParameter dateParameter = command.Parameters.Add("$date", SqliteType.Text);
                        lineParameter.Value = lineNo;

                        foreach (JToken token in array)
                        {
                            var obj = token as JObject;
                            boxParameter.Value = (string)obj?["BoxID"] ?? string.Empty;
                            timeParameter.Value = (string)obj?["Time"] ?? string.Empty;
                            dateParameter.Value = (string)obj?["Date"] ?? string.Empty;
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                }
            }
            catch
            {
                // Bỏ qua file cũ lỗi.
            }

            SetMeta(connection, marker);
        }

        private static string FindLegacyFile(string fileName)
        {
            string currentPath = Path.Combine(Directory.GetCurrentDirectory(), fileName);
            if (File.Exists(currentPath))
            {
                return currentPath;
            }

            string basePath = Path.Combine(AppContext.BaseDirectory, fileName);
            return File.Exists(basePath) ? basePath : null;
        }

        private static bool HasMeta(SqliteConnection connection, string key)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM meta WHERE meta_key = $key LIMIT 1;";
            command.Parameters.Add("$key", SqliteType.Text).Value = key;
            return command.ExecuteScalar() != null;
        }

        private static void SetMeta(SqliteConnection connection, string key)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO meta (meta_key, meta_value) VALUES ($key, $value);";
            command.Parameters.Add("$key", SqliteType.Text).Value = key;
            command.Parameters.Add("$value", SqliteType.Text).Value = "1";
            command.ExecuteNonQuery();
        }

        public static Dictionary<string, string> GetAllSettings()
        {
            lock (DbLock)
            {
                EnsureInitialized();
                var result = new Dictionary<string, string>(StringComparer.Ordinal);
                using SqliteCommand command = _connection.CreateCommand();
                command.CommandText = "SELECT setting_key, setting_value FROM settings;";
                using SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    result[reader.GetString(0)] = reader.GetString(1);
                }
                return result;
            }
        }

        public static void SaveSettings(IDictionary<string, string> settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            lock (DbLock)
            {
                EnsureInitialized();
                SaveSettings(_connection, null, settings);
            }
        }

        private static void SaveSettings(
            SqliteConnection connection,
            SqliteTransaction transaction,
            IDictionary<string, string> settings)
        {
            SqliteTransaction ownTransaction = transaction == null ? connection.BeginTransaction() : null;
            try
            {
                using SqliteCommand command = connection.CreateCommand();
                command.Transaction = ownTransaction ?? transaction;
                command.CommandText = @"
INSERT INTO settings (setting_key, setting_value) VALUES ($key, $value)
ON CONFLICT(setting_key) DO UPDATE SET setting_value = excluded.setting_value;";
                SqliteParameter keyParameter = command.Parameters.Add("$key", SqliteType.Text);
                SqliteParameter valueParameter = command.Parameters.Add("$value", SqliteType.Text);

                foreach (KeyValuePair<string, string> setting in settings)
                {
                    keyParameter.Value = setting.Key;
                    valueParameter.Value = setting.Value ?? string.Empty;
                    command.ExecuteNonQuery();
                }

                ownTransaction?.Commit();
            }
            finally
            {
                ownTransaction?.Dispose();
            }
        }

        private static void SeedDefaultErrorCatalog(SqliteConnection connection)
        {
            using SqliteTransaction transaction = connection.BeginTransaction();
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT OR IGNORE INTO error_catalog (id, content) VALUES ($id, $content);";
            SqliteParameter idParameter = command.Parameters.Add("$id", SqliteType.Integer);
            SqliteParameter contentParameter = command.Parameters.Add("$content", SqliteType.Text);
            for (int i = 0; i < DefaultErrorCatalog.Length; i++)
            {
                idParameter.Value = i + 1;
                contentParameter.Value = DefaultErrorCatalog[i];
                command.ExecuteNonQuery();
            }
            transaction.Commit();
            _errorCatalog = null;
        }

        private static Dictionary<int, string> LoadErrorCatalog(SqliteConnection connection)
        {
            var catalog = new Dictionary<int, string>();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT id, content FROM error_catalog;";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                catalog[reader.GetInt32(0)] = reader.GetString(1);
            }
            return catalog;
        }

        public static string GetErrorContent(int errorIndex)
        {
            if (errorIndex <= 0)
            {
                return string.Empty;
            }

            try
            {
                lock (DbLock)
                {
                    EnsureInitialized();
                    // Danh mục lỗi chỉ được import lúc khởi tạo nên cache trong bộ nhớ là đủ.
                    if (_errorCatalog == null)
                    {
                        _errorCatalog = LoadErrorCatalog(_connection);
                    }

                    if (_errorCatalog.TryGetValue(errorIndex, out string content))
                    {
                        return content ?? string.Empty;
                    }
                }
            }
            catch
            {
                // Không có DB thì trả về chuỗi an toàn phía dưới.
            }

            return "Lỗi PLC #" + errorIndex;
        }

        public static void AddErrorHistory(string content, string time)
        {
            lock (DbLock)
            {
                EnsureInitialized();
                using SqliteCommand command = _connection.CreateCommand();
                command.CommandText = "INSERT INTO error_history (content, log_time) VALUES ($content, $time);";
                command.Parameters.Add("$content", SqliteType.Text).Value = content ?? string.Empty;
                command.Parameters.Add("$time", SqliteType.Text).Value = time ?? string.Empty;
                command.ExecuteNonQuery();
                PurgeExpiredErrorHistory(_connection);
            }

            Action handler = ErrorHistoryChanged;
            if (handler != null)
            {
                try
                {
                    handler();
                }
                catch
                {
                    // Không để lỗi của màn hình History ảnh hưởng vòng ghi log.
                }
            }
        }

        private static void PurgeExpiredErrorHistory(SqliteConnection connection)
        {
            DateTime cutoff = DateTime.Now.AddDays(-ErrorHistoryRetentionDays);
            var expiredIds = new List<long>();

            using (SqliteCommand select = connection.CreateCommand())
            {
                select.CommandText = "SELECT id, log_time FROM error_history;";
                using SqliteDataReader reader = select.ExecuteReader();
                while (reader.Read())
                {
                    string logTime = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                    if (DateTime.TryParseExact(logTime, HistoryTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed)
                        && parsed < cutoff)
                    {
                        expiredIds.Add(reader.GetInt64(0));
                    }
                }
            }

            if (expiredIds.Count == 0)
            {
                return;
            }

            using SqliteTransaction transaction = connection.BeginTransaction();
            using SqliteCommand delete = connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM error_history WHERE id = $id;";
            SqliteParameter idParameter = delete.Parameters.Add("$id", SqliteType.Integer);
            foreach (long id in expiredIds)
            {
                idParameter.Value = id;
                delete.ExecuteNonQuery();
            }
            transaction.Commit();
        }

        public static List<ErrorHistoryRecord> GetErrorHistory(int limit = 1000)
        {
            if (limit < 1)
            {
                limit = 1;
            }

            lock (DbLock)
            {
                EnsureInitialized();
                var result = new List<ErrorHistoryRecord>();
                using SqliteCommand command = _connection.CreateCommand();
                command.CommandText = @"
SELECT content, log_time
FROM error_history
ORDER BY id DESC
LIMIT $limit;";
                command.Parameters.Add("$limit", SqliteType.Integer).Value = limit;
                using SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new ErrorHistoryRecord
                    {
                        Content_ = reader.GetString(0),
                        Time = reader.GetString(1)
                    });
                }
                return result;
            }
        }

        public static void AddBoxLog(int lineNo, string boxId, string time, string date)
        {
            if (lineNo != 1 && lineNo != 2)
            {
                throw new ArgumentOutOfRangeException(nameof(lineNo), "Chỉ hỗ trợ cụm 1 hoặc cụm 2.");
            }

            lock (DbLock)
            {
                EnsureInitialized();
                using SqliteCommand command = _connection.CreateCommand();
                command.CommandText = @"
INSERT INTO box_logs (line_no, box_id, log_time, log_date)
VALUES ($line, $box_id, $time, $date);";
                command.Parameters.Add("$line", SqliteType.Integer).Value = lineNo;
                command.Parameters.Add("$box_id", SqliteType.Text).Value = boxId ?? string.Empty;
                command.Parameters.Add("$time", SqliteType.Text).Value = time ?? string.Empty;
                command.Parameters.Add("$date", SqliteType.Text).Value = date ?? string.Empty;
                command.ExecuteNonQuery();
            }
        }

        public static List<BoxLogRecord> GetBoxLogsByDate(int lineNo, string date)
        {
            lock (DbLock)
            {
                EnsureInitialized();
                var result = new List<BoxLogRecord>();
                using SqliteCommand command = _connection.CreateCommand();
                command.CommandText = @"
SELECT box_id, log_time, log_date
FROM box_logs
WHERE line_no = $line AND log_date = $date
ORDER BY id DESC;";
                command.Parameters.Add("$line", SqliteType.Integer).Value = lineNo;
                command.Parameters.Add("$date", SqliteType.Text).Value = date ?? string.Empty;
                using SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new BoxLogRecord
                    {
                        BoxID = reader.GetString(0),
                        Time = reader.GetString(1),
                        Date = reader.GetString(2)
                    });
                }
                return result;
            }
        }
    }
}
