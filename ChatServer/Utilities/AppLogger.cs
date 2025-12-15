using Serilog;

namespace ChatServer.Utilities
{
    // 로깅(Logging) 설정을 담당하는 유틸리티 클래스입니다.
    public static class AppLogger
    {
        public static void Configure()
        {
            // Log, LoggerConfiguration: Serilog 네임스페이스
            // RollingInterval: Serilog 네임스페이스
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug() // 기록할 최소 레벨 설정 (Debug 이상 모두 기록)
                .WriteTo.Console()    // 콘솔(검은창)에도 출력하고
                // WriteTo.File: Serilog.Sinks.File 네임스페이스
                // rollingInterval: RollingInterval.Day -> 매일 새로운 파일 생성 (파일명에 날짜 포함: log20251215.txt)
                // retainedFileCountLimit: 10 -> 최대 10개까지만 보관하고 오래된 것은 삭제
                .WriteTo.File("logs/log.txt", 
                    rollingInterval: RollingInterval.Day, 
                    retainedFileCountLimit: 10) 
                .CreateLogger();      // 설정대로 로거 생성
        }
    }
}
