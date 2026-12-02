# ASP.NET Core 10 Web API + WinForms Tutorial DB 개발자 가이드 (1단계)

본 문서는 **WinForms + ASP.NET Core 10 Web API + EF Core 10 + Oracle 21c XE** 기반 튜토리얼의 **1단계(데이터베이스 설계, DDL 생성, DB 반영 및 테스트 데이터 주입)** 개발 결과 요약 및 후속 개발자를 위한 상세 기술 가이드입니다.

> **[안내] 1단계 범위**: 요구사항에 따라 1단계에서는 C# 애플리케이션 코딩을 진행하지 않고, 데이터베이스 모델링, Oracle 21c XE DDL 반영, 테스트 데이터 주입, DB 검증 및 개발자 가이드 문서를 완성하였습니다.

---

## 1. 프로젝트 및 기술 스택 개요

| 구분 | 사양 및 설정 |
|---|---|
| **개발 프레임워크** | .NET 10 (C# 14) |
| **API 백엔드** | ASP.NET Core 10 Web API (RESTful API, JWT/쿠키 인증 지원) |
| **클라이언트** | Windows Forms (`net10.0-windows`, MVP / MVVM 패턴 권장) |
| **ORM** | Entity Framework Core 10 (`Oracle.EntityFrameworkCore`) |
| **데이터베이스** | Oracle Database 21c Express Edition (Release 21.3.0.0.0) |
| **문자 인코딩** | UTF-8 (`AL32UTF8`, `VARCHAR2(N CHAR)` 세맨틱 적용) |

---

## 2. 데이터베이스 접속 및 연결 정보

### 2.1 Oracle DB 접속 정보
- **호스트(Host)**: `<DB_HOST>`
- **포트(Port)**: `1521`
- **서비스명(Service Name)**: `XEPDB1`
- **사용자(User)**: `<DB_USER>`
- **비밀번호(Password)**: `<DB_PASSWORD>`
- **기본 테이블스페이스**: `TS_USER25`

### 2.2 ASP.NET Core `appsettings.json` 권장 연결 문자열
```json
{
  "ConnectionStrings": {
    "OracleConnection": "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=<DB_HOST>)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=XEPDB1)));User Id=<DB_USER>;Password=<DB_PASSWORD>;"
  }
}
```
> **보안 안내**: 실제 접속정보는 저장소에 커밋하지 않습니다. API는 `dotnet user-secrets` 또는 환경변수(`ConnectionStrings__OracleConnection`, `Jwt__Key`)로, Python 스크립트는 환경변수(`DB_USER`, `DB_PASS`, `DB_HOST`, `DB_PORT`, `DB_SERVICE`)로 설정합니다.

---

## 3. 테스트 계정 접속 정보

튜토리얼 및 후속 Web API / WinForms 로그인 인증 테스트용 사전 주입 계정 정보입니다:

| 로그인 ID (`USERNAME`) | 비밀번호 해시 (`PASSWORD_HASH`, SHA-256) | 권한 (`ROLE`) | 사용자명 (`FULL_NAME`) | 상태 |
|---|---|---|---|:---:|
| **`admin`** | `f6267eed705d23d36f9f4dba6506e22defb66b5fb97a4cd914677eecf5901eb8` | **ADMIN** | 시스템 관리자 | 활성 |
| **`user11`** | `7003031d5355742f671e30ac8256c213757f3bf91f106b730761ea64983d6ed8` | **USER** | 홍길동 | 활성 |
| `manager` | `0efd32a9a084fbfe6b2a4dbfef6453ef5ec8bdaeeff213f5724bc248d6cb35ca` | MANAGER | 이순신 | 활성 |
| `user12` | `fa4803762828bcead9b062b1689bb617a22a36b325244585f6ce8d2054ff83cf` | USER | 강감찬 | 활성 |

> **비밀번호 해시 안내**: 튜토리얼의 일관성을 위해 표준 SHA-256 Hex 문자열(64자리)로 저장되어 있습니다. 후속 2단계 Web API 인증 로직 구현 시 동일한 SHA-256 또는 ASP.NET Core `PasswordHasher<T>` 검증 로직을 연계할 수 있습니다.

---

## 4. 데이터베이스 ERD (Entity Relationship Diagram)

```mermaid
erDiagram
    USERS ||--o{ ORDERS : "1:N 주문생성"
    USERS ||--o{ AUDIT_LOGS : "1:N 로그기록"
    CATEGORIES ||--o{ PRODUCTS : "1:N 상품분류"
    ORDERS ||--|{ ORDER_ITEMS : "1:N 주문상세"
    PRODUCTS ||--o{ ORDER_ITEMS : "1:N 품목포함"

    USERS {
        NUMBER_19 USER_ID PK "Identity"
        VARCHAR2_50 USERNAME UK "로그인 ID"
        VARCHAR2_256 PASSWORD_HASH "비밀번호 해시"
        VARCHAR2_50 FULL_NAME "이름"
        VARCHAR2_100 EMAIL "이메일"
        VARCHAR2_20 PHONE_NUMBER "연락처"
        VARCHAR2_20 ROLE "ADMIN / USER / MANAGER"
        NUMBER_1 IS_ACTIVE "1: 활성, 0: 비활성"
        TIMESTAMP CREATED_AT "생성일시"
        TIMESTAMP UPDATED_AT "수정일시"
    }

    CATEGORIES {
        NUMBER_10 CATEGORY_ID PK "Identity"
        VARCHAR2_100 CATEGORY_NAME "카테고리명"
        VARCHAR2_500 DESCRIPTION "설명"
        NUMBER_5 SORT_ORDER "정렬순서"
        NUMBER_1 IS_ACTIVE "1: 사용, 0: 미사용"
        TIMESTAMP CREATED_AT "등록일시"
    }

    PRODUCTS {
        NUMBER_19 PRODUCT_ID PK "Identity"
        NUMBER_10 CATEGORY_ID FK "카테고리 ID"
        VARCHAR2_30 PRODUCT_CODE UK "상품코드"
        VARCHAR2_150 PRODUCT_NAME "상품명"
        NUMBER_12_2 UNIT_PRICE "단가"
        NUMBER_10 STOCK_QUANTITY "재고수량"
        VARCHAR2_1000 DESCRIPTION "상품설명"
        NUMBER_1 IS_ACTIVE "1: 판매중, 0: 중지"
        TIMESTAMP CREATED_AT "등록일시"
        TIMESTAMP UPDATED_AT "수정일시"
    }

    ORDERS {
        NUMBER_19 ORDER_ID PK "Identity"
        VARCHAR2_30 ORDER_NO UK "주문번호"
        NUMBER_19 USER_ID FK "주문회원 ID"
        TIMESTAMP ORDER_DATE "주문일시"
        NUMBER_14_2 TOTAL_AMOUNT "총주문금액"
        VARCHAR2_20 ORDER_STATUS "PENDING/PAID/SHIPPED/DELIVERED/CANCELLED"
        VARCHAR2_300 SHIPPING_ADDRESS "배송지 주소"
        VARCHAR2_500 NOTES "주문 메모"
        TIMESTAMP CREATED_AT "생성일시"
        TIMESTAMP UPDATED_AT "수정일시"
    }

    ORDER_ITEMS {
        NUMBER_19 ORDER_ITEM_ID PK "Identity"
        NUMBER_19 ORDER_ID FK "주문 ID"
        NUMBER_19 PRODUCT_ID FK "상품 ID"
        NUMBER_12_2 UNIT_PRICE "주문시점 단가"
        NUMBER_10 QUANTITY "주문수량"
        NUMBER_14_2 SUB_TOTAL "소계 (단가 * 수량)"
        TIMESTAMP CREATED_AT "생성일시"
    }

    AUDIT_LOGS {
        NUMBER_19 LOG_ID PK "Identity"
        NUMBER_19 USER_ID FK "사용자 ID (선택)"
        VARCHAR2_50 ACTION "행위 (LOGIN, CREATE 등)"
        VARCHAR2_200 ENDPOINT "API 엔드포인트"
        VARCHAR2_10 METHOD "HTTP 메서드"
        NUMBER_5 STATUS_CODE "상태코드"
        VARCHAR2_50 IP_ADDRESS "클라이언트 IP"
        VARCHAR2_2000 DETAILS "상세 내용"
        TIMESTAMP CREATED_AT "발생일시"
    }
```

---

## 5. 테이블 상세 명세서

### 5.1 `USERS` (사용자 및 인증 마스터)
- **목적**: 시스템 사용자, 관리자 계정 정보 및 인증 권한 관리

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `USER_ID` | `NUMBER(19)` | NO | `IDENTITY` | 기본키 (PK: `PK_USERS`, 1부터 자동 증가) |
| `USERNAME` | `VARCHAR2(50 CHAR)` | NO | - | 로그인 아이디 (Unique: `UQ_USERS_USERNAME`) |
| `PASSWORD_HASH` | `VARCHAR2(256 CHAR)` | NO | - | 암호화된 비밀번호 해시 |
| `FULL_NAME` | `VARCHAR2(50 CHAR)` | NO | - | 사용자 실명 |
| `EMAIL` | `VARCHAR2(100 CHAR)` | YES | NULL | 이메일 주소 |
| `PHONE_NUMBER` | `VARCHAR2(20 CHAR)` | YES | NULL | 연락처 |
| `ROLE` | `VARCHAR2(20 CHAR)` | NO | `'USER'` | 권한 구분 (`ADMIN`, `USER`, `MANAGER`) |
| `IS_ACTIVE` | `NUMBER(1)` | NO | `1` | 활성 여부 (`1`: 정상, `0`: 비활성/탈퇴) |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 계정 등록일시 |
| `UPDATED_AT` | `TIMESTAMP` | YES | NULL | 정보 변경일시 |

---

### 5.2 `CATEGORIES` (상품 카테고리)
- **목적**: 상품 대/중분류 카테고리 트리 및 정렬 순서 관리

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `CATEGORY_ID` | `NUMBER(10)` | NO | `IDENTITY` | 기본키 (PK, 1부터 자동 증가) |
| `CATEGORY_NAME`| `VARCHAR2(100 CHAR)`| NO | - | 카테고리 명칭 |
| `DESCRIPTION` | `VARCHAR2(500 CHAR)`| YES | NULL | 카테고리 상세설명 |
| `SORT_ORDER` | `NUMBER(5)` | NO | `0` | 화면 노출 정렬 순서 |
| `IS_ACTIVE` | `NUMBER(1)` | NO | `1` | 사용 여부 (`1`: 사용, `0`: 미사용) |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 등록일시 |

---

### 5.3 `PRODUCTS` (상품/품목 마스터)
- **목적**: 판매 상품의 기본 정보, 단가, 재고 및 판매 상태 관리

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `PRODUCT_ID` | `NUMBER(19)` | NO | `IDENTITY` | 기본키 (PK) |
| `CATEGORY_ID` | `NUMBER(10)` | NO | - | 소속 카테고리 고유번호 (FK: `FK_PRODUCTS_CATEGORY`) |
| `PRODUCT_CODE` | `VARCHAR2(30 CHAR)` | NO | - | 상품 고유 코드 (Unique: `UQ_PRODUCTS_CODE`) |
| `PRODUCT_NAME` | `VARCHAR2(150 CHAR)`| NO | - | 상품명 |
| `UNIT_PRICE` | `NUMBER(12, 2)` | NO | `0` | 판매 단가 (`CHECK: UNIT_PRICE >= 0`) |
| `STOCK_QUANTITY`| `NUMBER(10)` | NO | `0` | 현재 가용 재고 (`CHECK: STOCK_QUANTITY >= 0`) |
| `DESCRIPTION` | `VARCHAR2(1000 CHAR)`| YES| NULL | 상품 설명 |
| `IS_ACTIVE` | `NUMBER(1)` | NO | `1` | 판매 상태 (`1`: 판매중, `0`: 판매중지) |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 등록일시 |
| `UPDATED_AT` | `TIMESTAMP` | YES | NULL | 수정일시 |

- **인덱스**: `IX_PRODUCTS_CATEGORY_ID` (`CATEGORY_ID`)

---

### 5.4 `ORDERS` (주문 마스터)
- **목적**: 고객의 주문 내역 및 배송 상태 마스터 관리

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `ORDER_ID` | `NUMBER(19)` | NO | `IDENTITY` | 기본키 (PK) |
| `ORDER_NO` | `VARCHAR2(30 CHAR)` | NO | - | 주문 식별번호 (Unique: `UQ_ORDERS_NO`) |
| `USER_ID` | `NUMBER(19)` | NO | - | 주문 고객 회원 ID (FK: `FK_ORDERS_USER`) |
| `ORDER_DATE` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 주문 생성일시 |
| `TOTAL_AMOUNT` | `NUMBER(14, 2)` | NO | `0` | 총 주문 결제 금액 |
| `ORDER_STATUS` | `VARCHAR2(20 CHAR)` | NO | `'PENDING'` | 상태 (`PENDING`, `PAID`, `SHIPPED`, `DELIVERED`, `CANCELLED`) |
| `SHIPPING_ADDRESS`| `VARCHAR2(300 CHAR)`| YES| NULL | 배송지 주소 |
| `NOTES` | `VARCHAR2(500 CHAR)`| YES| NULL | 배송 요청사항 및 메모 |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 생성일시 |
| `UPDATED_AT` | `TIMESTAMP` | YES | NULL | 수정일시 |

- **인덱스**: `IX_ORDERS_USER_ID` (`USER_ID`), `IX_ORDERS_DATE` (`ORDER_DATE`)

---

### 5.5 `ORDER_ITEMS` (주문 상세 품목)
- **목적**: 주문별 포함된 개별 상품 품목 및 구매 당시 단가/수량 관리

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `ORDER_ITEM_ID`| `NUMBER(19)` | NO | `IDENTITY` | 기본키 (PK) |
| `ORDER_ID` | `NUMBER(19)` | NO | - | 소속 주문 ID (FK: `FK_ORDER_ITEMS_ORDER`, ON DELETE CASCADE) |
| `PRODUCT_ID` | `NUMBER(19)` | NO | - | 주문 상품 ID (FK: `FK_ORDER_ITEMS_PRODUCT`) |
| `UNIT_PRICE` | `NUMBER(12, 2)` | NO | - | 주문 당시 적용 단가 |
| `QUANTITY` | `NUMBER(10)` | NO | - | 주문 수량 (`CHECK: QUANTITY > 0`) |
| `SUB_TOTAL` | `NUMBER(14, 2)` | NO | - | 품목별 합계금액 (`UNIT_PRICE * QUANTITY`) |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 생성일시 |

- **인덱스**: `IX_ORDER_ITEMS_ORDER_ID` (`ORDER_ID`), `IX_ORDER_ITEMS_PRODUCT_ID` (`PRODUCT_ID`)

---

### 5.6 `AUDIT_LOGS` (감사 및 Web API 요청 로그)
- **목적**: 시스템 접속 및 주요 Web API 엔드포인트 호출 이력 추적

| 컬럼명 | 데이터 타입 | Null | 기본값 | 제약조건 및 설명 |
|---|---|:---:|---|---|
| `LOG_ID` | `NUMBER(19)` | NO | `IDENTITY` | 기본키 (PK) |
| `USER_ID` | `NUMBER(19)` | YES | NULL | 행위자 ID (FK: `FK_AUDIT_LOGS_USER`, ON DELETE SET NULL) |
| `ACTION` | `VARCHAR2(50 CHAR)` | NO | - | 작업명 (`LOGIN`, `LOGOUT`, `CREATE_ORDER` 등) |
| `ENDPOINT` | `VARCHAR2(200 CHAR)`| YES | NULL | 호출 URL 경로 |
| `METHOD` | `VARCHAR2(10 CHAR)` | YES | NULL | HTTP 메서드 (`GET`, `POST`, `PUT`, `DELETE`) |
| `STATUS_CODE` | `NUMBER(5)` | YES | NULL | 응답 HTTP 상태 코드 |
| `IP_ADDRESS` | `VARCHAR2(50 CHAR)` | YES | NULL | 클라이언트 IP |
| `DETAILS` | `VARCHAR2(2000 CHAR)`| YES| NULL | 추가 파라미터 및 오류/성공 메시지 |
| `CREATED_AT` | `TIMESTAMP` | NO | `CURRENT_TIMESTAMP` | 로그 생성일시 |

- **인덱스**: `IX_AUDIT_LOGS_USER_ID` (`USER_ID`), `IX_AUDIT_LOGS_CREATED_AT` (`CREATED_AT`)

---

## 6. DB 반영 및 데이터 검증 결과

실행 스크립트(`sql/apply_db.py`)를 통해 Oracle 21c XE 데이터베이스에 성공적으로 반영된 결과입니다:

```text
============================================================
Oracle 21c XE DB 반영 작업 시작
Target: <DB_USER>@<DB_HOST>:1521/XEPDB1
============================================================

[1단계] 기존 테이블 정리 (존재 시 DROP)...
  - DROP AUDIT_LOGS: 성공
  - DROP ORDER_ITEMS: 성공
  - DROP ORDERS: 성공
  - DROP PRODUCTS: 성공
  - DROP CATEGORIES: 성공
  - DROP USERS: 성공

[2단계] DDL 실행 (sql/01_CREATE_TABLES.sql)...
  - 총 71개 DDL 문장 (테이블 6개, 인덱스 6개, 코멘트 59개) 정상 반영 완료

[3단계] 테스트 데이터 주입 (sql/02_INSERT_TEST_DATA.sql)...
  - 총 31개 DML 문장 정상 실행 및 커밋 완료

[4단계] DB 반영 결과 검증:
  생성된 테이블 목록: ['AUDIT_LOGS', 'CATEGORIES', 'ORDERS', 'ORDER_ITEMS', 'PRODUCTS', 'USERS']

  테이블별 데이터 건수:
    - AUDIT_LOGS     :   3 건
    - CATEGORIES     :   4 건
    - ORDERS         :   3 건
    - ORDER_ITEMS    :   6 건
    - PRODUCTS       :  10 건
    - USERS          :   4 건
```

---

## 7. 차기 단계(2단계) 개발자를 위한 EF Core 10 연동 가이드

차기 단계에서 ASP.NET Core 10 Web API와 WinForms에서 사용할 EF Core 엔티티 및 DbContext 구성 지침입니다:

### 7.1 권장 NuGet 패키지
```bash
dotnet add package Oracle.EntityFrameworkCore --version 10.*
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.*
```

### 7.2 C# 엔티티 모델 클래스 예시

```csharp
// Users.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("USERS")]
public class User
{
    [Key]
    [Column("USER_ID")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long UserId { get; set; }

    [Column("USERNAME")]
    [StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Column("PASSWORD_HASH")]
    [StringLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("FULL_NAME")]
    [StringLength(50)]
    public string FullName { get; set; } = string.Empty;

    [Column("EMAIL")]
    [StringLength(100)]
    public string? Email { get; set; }

    [Column("PHONE_NUMBER")]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Column("ROLE")]
    [StringLength(20)]
    public string Role { get; set; } = "USER";

    [Column("IS_ACTIVE")]
    public int IsActive { get; set; } = 1;

    [Column("CREATED_AT")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("UPDATED_AT")]
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
```

```csharp
// AppDbContext.cs
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Oracle 식별자 대소문자 매핑 호환성 보장
        modelBuilder.HasDefaultSchema("USER25");

        // 불리언 변환(int 0/1 <-> bool) 매핑이 필요한 경우 ValueConverter 등록 가능
    }
}
```

---

## 8. 디렉토리 구조 및 파일 목록

```text
c:\Users\jinso\source\261015b\1000\
├── prompt.md                    # 1단계 요구사항 명세
├── README.md                    # 1단계 개발 결과 요약 및 개발자 가이드 (본 문서)
└── sql\
    ├── 01_CREATE_TABLES.sql     # 테이블, 인덱스, 제약조건, 코멘트 생성 DDL
    ├── 02_INSERT_TEST_DATA.sql  # admin/user11 및 테스트 데이터 DML
    ├── 03_DROP_TABLES.sql       # 안전한 테이블 초기화 DDL
    └── apply_db.py              # Oracle 21c XE 접속, DDL/DML 실행 및 검증 자동화 스크립트
```

### DDL 및 테스트 데이터 재실행 명령어
터미널에서 언제든지 아래 명령어를 통해 데이터베이스를 초기화하고 재반영할 수 있습니다:
```bash
python sql/apply_db.py
```
