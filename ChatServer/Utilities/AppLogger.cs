using Serilog;

namespace ChatServer.Utilities
{
    // 로깅(Logging) 설정을 담당하는 유틸리티 클래스입니다.
    // 프로그램 실행 중 발생하는 정보를 콘솔창과 파일에 기록합니다.
    public static class AppLogger
    {
        // 로거 설정을 수행하는 함수
        public static void Configure()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug() // 기록할 최소 레벨 설정 (Debug 이상 모두 기록)
                .WriteTo.Console()    // 콘솔(검은창)에도 출력하고
                .WriteTo.File("logs/log.txt", rollingInterval: RollingInterval.Day) // 파일로도 저장 (매일 새로운 파일 생성)
                .CreateLogger();      // 설정대로 로거 생성
        }
    }
}
