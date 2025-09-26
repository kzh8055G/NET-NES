namespace Core
{
	public interface ILogger
	{
		void Log(string message);
	}
	
	public class FileLogger : ILogger
	{
		private readonly List<string> buffer = new List<string>();
		private readonly Mutex mutex = new Mutex(false, "Global\\MyLogFileLock");

		private string _logFilePath;
		private int _bufferSize;

		private const int MaxFlushCount = 100;
		private int _currentFlushCount = 0;

		public FileLogger(string logFilePath, int bufferSize = 10000)
		{
			_logFilePath = logFilePath;
			_bufferSize = bufferSize;
		}

		public void Log(string message)
		{
			if (_currentFlushCount > MaxFlushCount)
				return;
			
			lock (buffer)
			{
				buffer.Add(message);
				if (buffer.Count >= _bufferSize)
				{
					Flush();
				}
			}
		}

		private void Flush()
		{
			List<string> toWrite;
			lock (buffer)
			{
				toWrite = new List<string>(buffer);
				buffer.Clear();
			}

			mutex.WaitOne();
			try
			{
				File.AppendAllLines(_logFilePath, toWrite);
			}
			finally
			{
				mutex.ReleaseMutex();
				++_currentFlushCount;
			}
		}
	}
}