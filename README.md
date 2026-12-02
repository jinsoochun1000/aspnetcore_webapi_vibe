# TutorialBoard 개발자 가이드

ASP.NET Core 10 Web API + WinForms + Oracle 21c XE로 만든 **로그인 기반 CRUD 게시판** 튜토리얼 프로젝트입니다.
이 문서는 프로젝트에 새로 합류한 개발자가 **환경을 구성하고, 코드를 이해하고, 기능을 추가**할 수 있도록 안내합니다.

> 단계별 상세 자료(테이블 명세, ERD, 화면 설명)는 하위 문서를 참고하세요.
> - [db/README.md](db/README.md) — 1단계: DB 스키마와 테스트 데이터
> - [gemini38/README.md](gemini38/README.md) — 2단계: Web API와 WinForms 게시판

---

## 1. 한눈에 보기

| 항목 | 내용 |
|---|---|
| 서버 | ASP.NET Core 10 Web API (`net10.0`), JWT Bearer 인증, Swagger |
| 클라이언트 | WinForms (`net10.0-windows`) |
| 공용 라이브러리 | DTO와 엔티티 모델 (`net10.0` 클래스 라이브러리) |
| ORM | EF Core 10 + `Oracle.EntityFrameworkCore` 10.23.x (마이그레이션 없이 SQL 스크립트로 스키마 관리) |
| DB | Oracle Database 21c XE, PDB `XEPDB1`, 문자셋 `AL32UTF8` |
| 스크립트 | Python 3 + `oracledb` (DB 반영), `urllib` (API 통합 테스트) |

### 구성도

```text
┌──────────────────────┐   HTTP + JSON (camelCase)    ┌──────────────────────────┐   EF Core    ┌──────────────┐
│ TutorialBoard.WinForms│ ───────────────────────────▶ │ TutorialBoard.Api         │ ───────────▶ │ Oracle 21c XE│
│  LoginForm            │   Authorization: Bearer JWT  │  AuthController /api/auth │              │  USERS       │
│  MainBoardForm  ...   │ ◀─────────────────────────── │  PostsController /api/posts│ ◀─────────── │  POSTS       │
└──────────┬───────────┘     ApiResponse<T> 래퍼        └────────────┬─────────────┘              └──────────────┘
           │                                                        │
           └──────────── TutorialBoard.Shared (DTOs, Models) ───────┘
```

---

## 2. 폴더 구조

```text
antigravity_ide/
├── README.md                     # (이 문서) 개발자 가이드
├── db/                           # 1단계: 공용 DB 스키마
│   ├── README.md                 # 테이블 명세, ERD
│   ├── prompt.md                 # 1단계 요구사항 원문
│   └── sql/
│       ├── 01_CREATE_TABLES.sql  # USERS, CATEGORIES, PRODUCTS, ORDERS, ORDER_ITEMS, AUDIT_LOGS
│       ├── 02_INSERT_TEST_DATA.sql
│       ├── 03_DROP_TABLES.sql
│       └── apply_db.py           # DROP → CREATE → INSERT 일괄 실행
└── gemini38/                     # 2단계: 게시판 애플리케이션
    ├── README.md                 # API 명세, 화면 흐름
    ├── prompt.md                 # 2단계 요구사항 원문
    ├── TutorialBoard.slnx        # 솔루션 파일 (3개 프로젝트)
    ├── test_api.py               # API 통합 테스트 (실행 중인 서버 대상)
    ├── sql/
    │   ├── 01_CREATE_POSTS.sql   # POSTS 테이블 (USERS 참조)
    │   └── apply_posts.py        # POSTS 재생성 + 샘플 게시글 입력
    └── src/
        ├── TutorialBoard.Api/
        │   ├── Program.cs            # DI, JWT, CORS, Swagger, JSON 옵션
        │   ├── Controllers/          # AuthController, PostsController
        │   ├── Data/AppDbContext.cs  # 테이블·컬럼 매핑 (Fluent API)
        │   └── Services/             # JwtService, PasswordHelper
        ├── TutorialBoard.Shared/
        │   ├── DTOs/                 # ApiResponse<T>, Auth/Post 요청·응답 DTO
        │   └── Models/               # User, Post 엔티티
        └── TutorialBoard.WinForms/
            ├── Program.cs            # LoginForm → MainBoardForm 진입 흐름
            ├── Forms/                # Login, MainBoard, PostDetail, PostEdit
            └── Services/             # ApiClient(HttpClient 싱글턴), SessionManager
```

> `db/`의 테이블 중 API가 실제로 사용하는 것은 **`USERS`** 하나뿐입니다. 상품·주문 테이블은 1단계 학습용이며 현재 코드에서 참조하지 않습니다.

---

## 3. 개발 환경 준비

### 3.1 필수 도구
- .NET 10 SDK (WinForms 빌드를 위해 **Windows** 필요)
- Oracle 21c XE 접속 권한이 있는 계정
- Python 3.10 이상 + `pip install oracledb` (DB 스크립트용)
- 선택: Visual Studio 2022 17.14 이상 또는 VS Code + C# Dev Kit (`.slnx` 지원)

### 3.2 비밀값 관리 원칙
접속 정보와 키는 **저장소에 커밋하지 않습니다.** `appsettings.json`에는 빈 값만 있으며, 실제 값은 아래 방법으로 주입합니다.

| 사용처 | 설정 키 | 주입 방법 |
|---|---|---|
| API – DB 연결 | `ConnectionStrings:OracleConnection` | `dotnet user-secrets` 또는 환경변수 `ConnectionStrings__OracleConnection` |
| API – JWT 서명 키 | `Jwt:Key` (32바이트 이상) | `dotnet user-secrets` 또는 환경변수 `Jwt__Key` |
| Python DB 스크립트 | `DB_USER`, `DB_PASS`, `DB_HOST` (필수), `DB_PORT`, `DB_SERVICE` (기본 1521 / XEPDB1) | 환경변수 |
| `test_api.py` | `ADMIN_PASSWORD`, `USER11_PASSWORD` | 환경변수 |

API는 연결 문자열이나 JWT 키가 없으면 **시작 시점에 예외를 던지고 종료**합니다(fail-fast). 실제 접속 정보와 테스트 계정 비밀번호는 팀 담당자에게 받으세요.

> user-secrets는 `ASPNETCORE_ENVIRONMENT=Development`일 때만 로드됩니다. `launchSettings.json`의 기본 프로필(`TutorialBoard.Api`)이 이 값을 설정합니다.

---

## 4. 처음 실행하기

아래 예시는 PowerShell 기준입니다. 저장소의 `antigravity_ide` 폴더에서 시작합니다.

### 4.1 DB 구성 (최초 1회)

```powershell
$env:DB_USER = "<DB_USER>"; $env:DB_PASS = "<DB_PASSWORD>"; $env:DB_HOST = "<DB_HOST>"

python db/sql/apply_db.py          # 1단계 테이블 + 테스트 계정 4개(admin, user11, manager, user12)
python gemini38/sql/apply_posts.py # POSTS 테이블 + 샘플 게시글
```

**순서가 중요합니다.** `POSTS`는 `USERS`를 FK로 참조하므로 반드시 `apply_db.py` 다음에 `apply_posts.py`를 실행합니다. (주의 사항은 [8장](#8-알려진-제약과-주의-사항) 참고)

### 4.2 API 비밀값 설정 (최초 1회)

```powershell
cd gemini38/src/TutorialBoard.Api
dotnet user-secrets set "ConnectionStrings:OracleConnection" "Data Source=<DB_HOST>:1521/XEPDB1;User Id=<DB_USER>;Password=<DB_PASSWORD>;Pooling=false;Connection Timeout=15;"
dotnet user-secrets set "Jwt:Key" "<32바이트 이상 무작위 문자열>"
```

JWT 키는 `python -c "import secrets; print(secrets.token_urlsafe(48))"`로 생성할 수 있습니다.

> `Pooling=false`는 standalone Oracle XE에서 ODP.NET의 HA/ONS 대기 지연을 피하기 위한 설정입니다.

### 4.3 빌드와 실행

```powershell
cd gemini38
dotnet build TutorialBoard.slnx

# 터미널 1: API (http://localhost:5000, 루트 접속 시 /swagger로 이동)
dotnet run --project src/TutorialBoard.Api

# 터미널 2: WinForms 클라이언트
dotnet run --project src/TutorialBoard.WinForms
```

로그인 창의 [API 서버] 입력란 기본값은 `http://localhost:5000`입니다. 테스트 계정 버튼은 **아이디만** 채워 주므로 비밀번호는 직접 입력합니다.

### 4.4 통합 테스트

API를 띄운 상태에서 실행합니다.

```powershell
$env:ADMIN_PASSWORD = "<...>"; $env:USER11_PASSWORD = "<...>"
python gemini38/test_api.py
```

검증 항목: 두 계정 로그인 → 목록·상세·등록·수정·삭제 각각에 대해 **토큰 없이 401 차단**과 **토큰 포함 시 정상 처리** → 상세 조회 시 조회수 증가.
테스트 중 생성한 게시글은 마지막 단계에서 삭제됩니다.

---

## 5. 코드 구조와 핵심 흐름

### 5.1 인증 흐름

1. WinForms `LoginForm` → `ApiClient.LoginAsync()` → `POST /api/auth/login`
2. `AuthController`가 `USERS`에서 계정을 찾고(대소문자 무시), `IS_ACTIVE = 1`인지 확인한 뒤 `PasswordHelper.VerifyPassword()`로 SHA-256 해시를 비교합니다.
3. `JwtService.GenerateToken()`이 아래 클레임으로 토큰을 발급합니다. 만료 시간은 `Jwt:ExpireMinutes`(기본 480분)입니다.

   | 클레임 | 값 |
   |---|---|
   | `ClaimTypes.NameIdentifier` | `USER_ID` |
   | `ClaimTypes.Name` | `USERNAME` |
   | `ClaimTypes.GivenName` | `FULL_NAME` (게시글 작성자명으로 사용) |
   | `ClaimTypes.Role` | `ADMIN` / `USER` / `MANAGER` |

4. 클라이언트의 `SessionManager.SetUser()`가 사용자 정보를 보관하고 `ApiClient`의 기본 헤더에 `Authorization: Bearer <token>`을 설정합니다. 이후 모든 요청에 토큰이 자동으로 붙습니다.

토큰 검증은 Issuer, Audience, 서명 키, 만료 시간을 모두 확인하며 `ClockSkew = 0`입니다(만료 즉시 거부).

### 5.2 권한 규칙

| 동작 | 엔드포인트 | 조건 |
|---|---|---|
| 로그인 | `POST /api/auth/login` | 없음 |
| 내 정보 | `GET /api/auth/me` | 로그인 |
| 목록 조회(검색) | `GET /api/posts?keyword=` | 로그인 |
| 상세 조회(조회수 +1) | `GET /api/posts/{id}` | 로그인 |
| 등록 | `POST /api/posts` | 로그인 |
| 수정 | `PUT /api/posts/{id}` | 작성자 본인 또는 `ADMIN` (아니면 403) |
| 삭제 | `DELETE /api/posts/{id}` | 작성자 본인 또는 `ADMIN` (아니면 403) |

권한 판단은 **서버(`PostsController`)가 최종 책임**을 집니다. WinForms의 `SessionManager.IsAdmin`과 작성자 비교 로직은 버튼 활성화 같은 UI 편의용일 뿐입니다. 새 기능을 추가할 때도 서버 쪽 검사를 반드시 넣으세요.

### 5.3 응답 규약 — `ApiResponse<T>`

모든 API는 같은 래퍼로 응답합니다(`TutorialBoard.Shared/DTOs/ApiResponse.cs`).

```json
{ "success": true, "message": "게시글 3건을 조회하였습니다.", "data": [ ... ], "errors": null }
```

- 성공: `ApiResponse<T>.Ok(data, message)`
- 실패: `ApiResponse<T>.Fail(message)` + 적절한 HTTP 상태코드(400/401/403/404)
- JSON은 **camelCase**이며, 한글이 `\uXXXX`로 이스케이프되지 않도록 `JavaScriptEncoder`에 `UnicodeRanges.All`을 설정했습니다.
- `message`는 사용자에게 그대로 보여 줄 수 있는 한국어 문장으로 작성합니다.

### 5.4 데이터 매핑

- 엔티티(`User`, `Post`)는 Shared 프로젝트에 있고, 테이블·컬럼 이름은 `AppDbContext.OnModelCreating()`에서 Fluent API로 대문자 Oracle 이름에 매핑합니다.
- **EF 마이그레이션은 사용하지 않습니다.** 스키마 변경은 SQL 스크립트를 먼저 수정·적용한 뒤 `AppDbContext` 매핑을 맞춥니다.
- PK는 Oracle `IDENTITY` 컬럼(`GENERATED BY DEFAULT AS IDENTITY`)이며 EF에서는 `ValueGeneratedOnAdd()`로 표시합니다.
- 한글 길이 문제를 피하기 위해 문자열 컬럼은 `VARCHAR2(n CHAR)`를 사용합니다.
- `POSTS.AUTHOR_NAME`은 작성 시점의 `FULL_NAME`을 복사해 둔 **비정규화 컬럼**입니다. 사용자 이름이 바뀌어도 기존 글의 작성자명은 바뀌지 않습니다.
- 시간은 `DateTime.UtcNow`로 저장합니다.

### 5.5 WinForms 클라이언트

- **디자이너 파일 없이** 각 Form의 생성자에서 컨트롤을 코드로 만듭니다. 레이아웃은 `Location`/`Width` 고정 좌표 방식입니다.
- `ApiClient`와 `SessionManager`는 싱글턴(`Instance`)입니다. HTTP 호출은 반드시 `ApiClient`를 거치게 하고, 예외는 `ApiResponse.Fail(...)`로 바꿔 반환해 Form이 `Success` 여부만 확인하면 되도록 합니다.
- 화면 흐름: `LoginForm`(모달) → `MainBoardForm`(목록·검색·등록·상세·수정·삭제, 행 더블클릭 시 상세) → `PostDetailForm` / `PostEditForm`.

---

## 6. 기능 추가 가이드

새 API 기능(예: 댓글)을 추가할 때의 권장 순서입니다.

1. **DB** — `gemini38/sql/`에 DDL 스크립트(`02_CREATE_COMMENTS.sql` 등)와 적용 스크립트를 추가합니다. 접속 정보는 환경변수로 읽습니다.
2. **Shared** — `Models/`에 엔티티, `DTOs/`에 요청·응답 DTO를 추가합니다. 입력 검증은 DataAnnotations(`[Required]`, `[StringLength]`)로 선언하고 오류 메시지는 한국어로 씁니다.
3. **Api**
   - `AppDbContext`에 `DbSet`과 Fluent 매핑을 추가합니다.
   - `Controllers/`에 컨트롤러를 추가합니다. 클래스에 `[Authorize]`를 붙이고, 공개가 필요한 액션만 `[AllowAnonymous]`로 엽니다.
   - 응답은 `ApiResponse<T>`로 감싸고 `[ProducesResponseType]`을 달아 Swagger에 노출합니다.
   - 소유자 검사가 필요하면 `PostsController.GetCurrentUserFromClaims()`와 같은 패턴을 따릅니다.
4. **WinForms** — `ApiClient`에 `XxxAsync()` 메서드를 추가하고 Form에서 호출합니다.
5. **테스트** — `test_api.py`에 "미인증 차단"과 "인증 후 성공"을 한 쌍으로 추가합니다.

---

## 7. 설정 레퍼런스

`gemini38/src/TutorialBoard.Api/appsettings.json`

| 키 | 기본값 | 설명 |
|---|---|---|
| `ConnectionStrings:OracleConnection` | (빈 값, 필수) | Oracle 연결 문자열 |
| `Jwt:Key` | (빈 값, 필수) | HMAC-SHA256 서명 키, 32바이트 이상 |
| `Jwt:Issuer` | `TutorialBoardApi` | 토큰 발급자 |
| `Jwt:Audience` | `TutorialBoardClient` | 토큰 대상 |
| `Jwt:ExpireMinutes` | `480` | 토큰 유효 시간(분) |

포트는 `Properties/launchSettings.json`의 `applicationUrl`(`http://localhost:5000`)에서 바꿉니다. 바꾸면 WinForms 로그인 창의 API 서버 주소와 `test_api.py`의 URL도 함께 수정해야 합니다.

---

## 8. 알려진 제약과 주의 사항

튜토리얼 목적이라 단순화한 부분입니다. 운영 환경에 가져가기 전에 반드시 검토하세요.

**보안**
- 비밀번호를 **솔트 없는 SHA-256**으로 저장합니다. 운영에서는 `PasswordHasher<T>`(PBKDF2) 같은 방식으로 바꿔야 합니다. 바꿀 때는 `PasswordHelper`와 `02_INSERT_TEST_DATA.sql`의 해시를 함께 교체합니다.
- 로그인 실패 메시지가 "존재하지 않는 계정"과 "비밀번호 불일치"를 구분해서 알려 주므로, 계정 존재 여부를 추측할 수 있습니다.
- CORS가 `AllowAll`이고, Swagger가 모든 환경에서 켜져 있으며, `RequireHttpsMetadata = false`(HTTP 허용)입니다.
- 과거 커밋에 DB 비밀번호와 JWT 키가 평문으로 남아 있습니다. 현재 사용하는 값은 교체된 값이어야 합니다.

**DB 스크립트**
- `apply_db.py`는 `USERS`를 `CASCADE CONSTRAINTS`로 삭제합니다. 이때 `POSTS`의 FK만 사라지고 `POSTS` 테이블은 남습니다. **`apply_db.py`를 다시 실행했다면 `apply_posts.py`도 반드시 다시 실행**하세요.
- `apply_posts.py`의 샘플 게시글은 `AUTHOR_ID`를 1, 2로 고정해 넣습니다. `USERS`를 새로 만든 직후 ID가 1(admin), 2(user11)라고 가정합니다.
- 샘플 데이터의 `CREATED_AT`은 DB의 `CURRENT_TIMESTAMP`(서버 로컬 시간)이고, API로 작성한 글은 UTC입니다. 두 시간대가 섞여 있습니다.

**기능**
- 목록 조회에 페이징이 없습니다. 게시글이 많아지면 `Skip/Take`를 추가해야 합니다.
- 목록 검색은 `ToLower().Contains()`로 처리되어 인덱스를 타지 않습니다.
- WinForms는 토큰이 만료(401)돼도 자동으로 로그아웃하지 않고 실패 메시지만 표시합니다. 다시 로그인해야 합니다.
- 상세 조회(`GET /api/posts/{id}`)를 호출할 때마다 조회수가 오릅니다. 수정 화면에 들어가려고 조회해도 증가합니다.

**정리 대상**
- `TutorialBoard.Api/WeatherForecast.cs`와 `TutorialBoard.Api.http`(포트 5229, `/weatherforecast`)는 프로젝트 템플릿이 만든 파일로, 현재 코드에서 사용하지 않습니다.
- 단위 테스트 프로젝트가 없습니다. 검증은 `test_api.py` 통합 테스트에만 의존합니다.

---

## 9. 문제 해결

| 증상 | 원인과 해결 |
|---|---|
| API 시작 시 `ConnectionStrings:OracleConnection 이 설정되지 않았습니다` | user-secrets가 없거나 Development 환경이 아닙니다. `dotnet run`을 기본 프로필로 실행했는지, `dotnet user-secrets list`에 값이 있는지 확인하세요. |
| `Jwt:Key 가 설정되지 않았거나 32바이트 미만입니다` | 32바이트 이상인 키를 설정하세요. |
| 연결이 오래 걸리다가 시간 초과 | 연결 문자열에 `Pooling=false`가 있는지, `<DB_HOST>:1521`에 접근할 수 있는지 확인하세요. |
| 로그인하면 401 "존재하지 않는 사용자 계정" | `apply_db.py`를 실행하지 않았거나 다른 스키마에 접속한 경우입니다. |
| 게시글 작성 시 FK 오류 | `USERS`를 다시 만든 뒤 `POSTS`를 다시 만들지 않은 경우입니다. `apply_posts.py`를 실행하세요. |
| Python 스크립트 출력의 한글이 깨짐 | UTF-8 출력 설정은 `apply_db.py`에만 있습니다. 콘솔에서 `chcp 65001`을 실행하거나 `$env:PYTHONIOENCODING="utf-8"`을 설정하세요. |
| WinForms에서 "목록 조회 실패: Unauthorized" | 토큰이 만료되었습니다. 로그아웃 후 다시 로그인하세요. |
