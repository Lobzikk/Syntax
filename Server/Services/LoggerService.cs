using System;
using System.IO;

namespace Server.Services
{
    public interface ILoggerService
    {
        void Log(string routeName);
    }

    public class LoggerService : ILoggerService
    {
        private readonly string _filePath;
        private readonly TextWriter _outputStream;

        public LoggerService(string filePath, TextWriter? ostream = null)
        {
            _filePath = filePath;
            _outputStream = ostream ?? Console.Out;
        }

        public void Log(string routeName)
        {
            string logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Вызван рут: {routeName}";

            _outputStream.WriteLine(logMessage);

            try
            {
                File.AppendAllText(_filePath, logMessage + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _outputStream.WriteLine($"[ERROR] Не удалось записать в файл лога: {ex.Message}");
            }
        }
    }
}