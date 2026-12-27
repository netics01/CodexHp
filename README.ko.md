# CodexHp

[English](README.md)

**Windows 11 작업 표시줄에서 Codex의 남은 사용 한도를 확인하세요.**

게임 속 HP처럼 한도를 쓸수록 막대가 줄어듭니다. 마우스를 올리면 다음 주간 초기화 시각과 남은 시간이 보입니다.

<p align="center">
  <picture>
    <source media="(max-width: 540px)" srcset="docs/assets/readme/codexhp-taskbar-compact.png">
    <img src="docs/assets/readme/codexhp-taskbar.png" width="770" alt="Windows 작업 표시줄에 표시된 CodexHp. 툴팁에 다음 주간 초기화 시각인 화요일 15시 5분과 그때까지 남은 3일 3시간 10분이 표시됩니다.">
  </picture>
</p>

## 사용 한도와 초기화 시간

<p align="center">
  <img src="docs/assets/readme/codexhp-at-a-glance.ko.png" width="650" alt="파란 막대는 5시간 한도가 100%, 빨간 막대는 주간 한도가 70% 남았음을 보여줍니다. 얇은 게이지는 초기화까지 남은 시간, 오른쪽 그래프는 토큰 활동입니다.">
</p>

빨간 막대의 **남은 주간 한도**와 바로 아래 얇은 게이지의 **남은 시간**을 비교해 보세요. 예시에서는 주간 한도가 **70%** 남았습니다. 초기화까지 남은 3일 3시간 10분은 일주일의 <strong>약 45%</strong>입니다. 지금까지의 속도라면 다음 초기화까지 여유가 있습니다.

- 얇은 게이지 한 칸은 파란 막대 아래에서 1시간, 빨간 막대 아래에서 하루를 뜻합니다.
- 오른쪽 그래프는 이 PC의 세션에서 발생한 최근 토큰 활동만 집계합니다. 요금은 계산하지 않습니다.

화면에 표시된 수치는 예시입니다.

## 초기화권 (Banked resets)

Codex 계정에 초기화권이 있다면 5시간 한도 막대 자리에 티켓을 표시할 수 있습니다. 티켓에는 보유 수량과 가장 가까운 만료까지 남은 시간이 표시됩니다.

<p align="center">
  <img src="docs/assets/readme/codexhp-reset-credits.png" width="348" alt="초기화권 3장 중 가까운 두 만료 시각은 월요일과 화요일 11시 55분입니다. 둘 다 화요일 15시 5분 주간 초기화보다 이릅니다.">
</p>

툴팁의 **Expires**와 **Week reset**을 비교해 보세요. 예시에서는 3장 중 2장이 주간 초기화 전에 만료됩니다. 두 번째 초기화권의 만료 시각은 화요일 11시 55분으로, 주간 초기화보다 **3시간 10분** 이릅니다.

**Settings → General → Upper bar (Codex) → Banked resets**에서 켤 수 있습니다. CodexHp는 확인된 만료 시각 중 가장 가까운 두 개를 보여줍니다. 초기화권은 조회만 가능합니다.

## 서비스 상태

서비스에 장애가 발생하면 왼쪽 가장자리에 주황색 줄이 나타납니다. 마우스를 올리면 영향을 받는 제품과 기능을 확인할 수 있습니다.

<p align="center">
  <img src="docs/assets/readme/codexhp-service-issue.png" width="420" alt="OpenAI 서비스 장애 예시. 오버레이 왼쪽에 주황색 줄이 나타나고 툴팁에 영향을 받는 API와 Codex 기능이 표시됩니다.">
</p>

## 배치와 모양

오버레이나 트레이 아이콘을 더블클릭하면 **Settings**가 열립니다.

<p align="center">
  <img src="docs/assets/readme/codexhp-placement.png" width="740" alt="다크·라이트 테마의 작업 표시줄과 크기를 키우고 청록색·보라색으로 바꿔 데스크톱에 배치한 오버레이 예시.">
</p>

- **Overlay Position** — 작업 표시줄이나 원하는 모니터의 아무 위치로 드래그할 수 있습니다. 모니터, 작업 표시줄, DPI가 바뀌면 위치를 자동으로 조정합니다.
- **Colors**와 **Appearance** — 시스템 테마를 따르거나 라이트·다크를 선택할 수 있습니다. 테마별 색상과 오버레이·게이지·그래프 크기를 조절할 수 있습니다.
- **General** — Windows와 함께 시작할지, ChatGPT 또는 Claude가 실행 중일 때만 표시할지 설정합니다. 같은 모니터에서 전체 화면 앱을 사용하면 오버레이가 숨겨집니다.

## Claude 데스크톱 지원 (초기 단계)

Claude 데스크톱 앱에 로그인하면 활성 창에 따라 Codex와 Claude 표시가 자동으로 전환됩니다. 그래프에서 현재 서비스 이름을 확인할 수 있습니다. 다른 서비스의 한도도 확인할 수 있으면 툴팁 하단에 요약 게이지가 나타납니다. 한 서비스로 고정하려면 **Settings → General → Provider**에서 선택하세요.

브라우저·CLI·편집기에서 Claude를 사용하더라도 한도 표시에는 데스크톱 앱이 필요합니다. 상단 막대는 항상 5시간 한도를 표시하며 그래프는 Claude Code 세션을 기준으로 합니다. 값이 갱신되지 않으면 30분 뒤 흐려지고 2시간 뒤 숨겨집니다.

## 데이터와 개인정보

CodexHp에 따로 로그인할 필요가 없습니다. 인증 토큰을 설정이나 로그에 저장하거나 개발자 서버로 전송하지 않습니다.

- **Codex** — 기존 로그인 캐시(`%CODEX_HOME%\auth.json` 또는 `%USERPROFILE%\.codex\auth.json`)를 읽어 `chatgpt.com`에 사용량을 요청합니다.
- **Claude** — 데스크톱 앱의 사용량 기록과 캐시된 사용량 응답을 읽습니다. Claude 로그인 토큰이나 쿠키를 읽거나 Claude에 사용량을 요청하지 않습니다.
- **토큰 활동** — 이 PC의 Codex와 Claude Code 세션 로그를 읽습니다.
- **그 외 요청** — `status.openai.com`과 `status.claude.com`에서 장애를, GitHub Releases에서 새 버전을 확인합니다.

## 설치

Windows 11 x64(빌드 22000 이상)와 Codex를 사용할 수 있는 계정으로 로그인한 ChatGPT 데스크톱 앱이 필요합니다. Claude는 선택 사항입니다.

> [!WARNING]
> 현재 릴리스는 Authenticode 코드 서명이 없습니다. SmartScreen이나 Smart App Control이 경고하거나 차단할 수 있습니다. 이 저장소에서만 내려받으세요.

1. [최신 릴리스](https://github.com/netics01/CodexHp/releases/latest)에서 `CodexHp-Setup-<version>-x64.exe`를 내려받습니다.
2. 파일의 SHA-256 해시가 릴리스의 `SHA256SUMS.txt`에서 같은 파일명 옆에 적힌 값과 일치하는지 확인합니다. 아래 명령의 `<version>`은 내려받은 버전으로 바꿉니다.

   ```powershell
   Get-FileHash .\CodexHp-Setup-<version>-x64.exe -Algorithm SHA256
   ```

3. 설치 프로그램을 실행합니다. 현재 사용자 계정의 `%LocalAppData%\Programs\CodexHp`에 설치됩니다. CodexHp를 실행하면 작업 표시줄에서 한도 막대를 확인할 수 있습니다.

**포터블** — 같은 릴리스에서 `CodexHp-Portable-<version>-x64.exe`를 내려받습니다. 자동 시작을 켜기 전에 다운로드 폴더 밖으로 옮기세요. 아직 WinGet으로는 배포하지 않습니다.

**업데이트** — CodexHp는 시작할 때와 매주 GitHub에서 새 버전을 확인합니다. 다운로드와 설치는 사용자가 직접 진행합니다.

## 피드백

작은 불편이나 개선 아이디어도 [GitHub Issues](https://github.com/netics01/CodexHp/issues)에 편하게 남겨 주세요. 제가 직접 읽고 하나씩 개선해 나가겠습니다.

## 프로젝트 정보

CodexHp는 초기 단계의 비공식 프로젝트입니다. OpenAI나 Anthropic과 제휴·보증·지원 관계가 없습니다. 공개되지 않은 엔드포인트와 앱 파일에 의존하므로 ChatGPT, Codex, Claude 또는 Windows가 바뀌면 일부 기능이 영향을 받을 수 있습니다.

<details>
<summary>소스에서 빌드</summary>

`global.json`의 최소 버전을 충족하는 정식 .NET 11 SDK 중 설치된 가장 최신 버전을 사용합니다. 실행 중인 CodexHp를 먼저 종료하세요.

```powershell
pwsh -NoProfile -File .\scripts\Verify-Core.ps1
.\out\win-x64\CodexHp.exe
```

로컬 빌드는 About에 **CodexHp-Dev**로 표시되며 [시뮬레이션 도구](docs/development-simulation.md)를 포함합니다. Git은 빌드 결과물인 `out\win-x64`를 추적하지 않습니다.

설치 프로그램을 빌드하려면 Inno Setup 6을 설치하고 `pwsh -NoProfile -File .\scripts\Build-Installer.ps1`을 실행합니다. 결과물은 `out\installer`에 생성됩니다. 공식 릴리스 절차는 [AGENTS.md](AGENTS.md)를 참고하세요. 릴리스마다 빌드와 검증에 사용한 SDK 버전을 기록합니다.

</details>

[변경 이력](CHANGELOG.md) · [Apache License 2.0](LICENSE)
