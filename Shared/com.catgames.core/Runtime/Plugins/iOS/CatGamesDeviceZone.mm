// 그 순간의 기기 시간대가 UTC 보다 앞선 초 (DeviceZone.cs 가 부른다).
// .NET 의 TimeZoneInfo 는 iOS 에서 찾는 파일이 없어 한 번 읽는 데 수백 ms 가 걸린다. 시스템의 표는 곧바로 답한다.
// 구조체는 여기서만 다룬다: C# 으로는 수 하나만 건너가 배치가 어긋날 일이 없다.
#include <stdint.h>
#include <time.h>

extern "C" int32_t CatGamesUtcOffset(int64_t utcSeconds)
{
    // 앱을 켜 둔 채 시간대가 바뀌었을 수 있다
    tzset();
    time_t time = (time_t)utcSeconds;
    struct tm local;
    return localtime_r(&time, &local) == NULL ? 0 : (int32_t)local.tm_gmtoff;
}
