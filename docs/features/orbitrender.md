# OrbitRender 렌더

[OrbitRender](https://github.com/imnyang/OrbitRender)에서 **Mod Overlay**를 켜면
텍스트, 도형, 키뷰어가 오버레이에 배치된 모습으로 영상에 들어갑니다.

[TUFReplay 리플레이](tufreplay.md)로 영상을 만들 때는 Element가 오버레이 캔버스를
렌더러에 전달합니다. 키뷰어는 기록된 입력과 리플레이 시간을 따라갑니다.
녹화 시작 시점의 키 카운트가 있으면 그 값부터 이어서 셉니다.

렌더 중에는 시도 횟수가 늘지 않습니다. 영상에 표시한 키 입력도 플레이어의 누적 횟수에 더하지 않습니다.
