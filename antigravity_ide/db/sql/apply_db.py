import os
import sys
import oracledb

# UTF-8 출력 보장
if sys.platform == "win32":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")

# 접속정보는 환경변수로 주입합니다: DB_USER, DB_PASS, DB_HOST, DB_PORT, DB_SERVICE
def _require_env(name):
    value = os.environ.get(name)
    if not value:
        sys.exit(f"환경변수 {name} 가 설정되지 않았습니다.")
    return value

DB_USER = _require_env("DB_USER")
DB_PASS = _require_env("DB_PASS")
DB_HOST = _require_env("DB_HOST")
DB_PORT = int(os.environ.get("DB_PORT", "1521"))
DB_SERVICE = os.environ.get("DB_SERVICE", "XEPDB1")

BASE_DIR = os.path.dirname(os.path.abspath(__file__))

def split_sql_statements(sql_text):
    """간단하고 안전하게 SQL 세미콜론 기준으로 문장을 분리"""
    statements = []
    current = []
    in_plsql = False
    
    for line in sql_text.splitlines():
        trimmed = line.strip()
        # 주석 라인 건너뛰기
        if trimmed.startswith("--"):
            continue
        if not trimmed:
            continue
            
        current.append(line)
        if trimmed.endswith(";"):
            stmt = "\n".join(current).strip()
            if stmt.endswith(";"):
                stmt = stmt[:-1].strip()
            if stmt:
                statements.append(stmt)
            current = []
            
    if current:
        stmt = "\n".join(current).strip()
        if stmt:
            statements.append(stmt)
            
    return statements

def run():
    print("=" * 60)
    print("Oracle 21c XE DB 반영 작업 시작")
    print(f"Target: {DB_USER}@{DB_HOST}:{DB_PORT}/{DB_SERVICE}")
    print("=" * 60)

    conn = oracledb.connect(
        user=DB_USER,
        password=DB_PASS,
        host=DB_HOST,
        port=DB_PORT,
        service_name=DB_SERVICE
    )
    cursor = conn.cursor()

    # 1. DROP EXISTING TABLES (Clean Slate)
    tables_to_drop = [
        "AUDIT_LOGS",
        "ORDER_ITEMS",
        "ORDERS",
        "PRODUCTS",
        "CATEGORIES",
        "USERS"
    ]
    print("\n[1단계] 기존 테이블 정리 (존재 시 DROP)...")
    for tbl in tables_to_drop:
        try:
            cursor.execute(f"DROP TABLE {tbl} CASCADE CONSTRAINTS PURGE")
            print(f"  - DROP {tbl}: 성공")
        except oracledb.DatabaseError as e:
            error, = e.args
            if error.code == 942:  # ORA-00942: table or view does not exist
                print(f"  - DROP {tbl}: 미존재 (Pass)")
            else:
                print(f"  - DROP {tbl} 오류: {error.message}")

    # 2. CREATE TABLES & CONSTRAINTS & COMMENTS
    ddl_file = os.path.join(BASE_DIR, "01_CREATE_TABLES.sql")
    print(f"\n[2단계] DDL 실행 ({ddl_file})...")
    with open(ddl_file, "r", encoding="utf-8") as f:
        ddl_content = f.read()

    ddl_statements = split_sql_statements(ddl_content)
    print(f"  - 총 {len(ddl_statements)}개 DDL 문장 실행 예정")
    for idx, stmt in enumerate(ddl_statements, 1):
        try:
            cursor.execute(stmt)
            # 첫 단어 출력
            first_word = stmt.split()[0].upper() if stmt.split() else ""
            target_name = stmt.split()[2] if len(stmt.split()) > 2 else ""
            print(f"  [{idx:02d}/{len(ddl_statements):02d}] {first_word} {target_name} -> OK")
        except Exception as ex:
            print(f"  [{idx:02d}/{len(ddl_statements):02d}] DDL 실패:\n{stmt}\nError: {ex}")
            raise

    # 3. INSERT TEST DATA
    dml_file = os.path.join(BASE_DIR, "02_INSERT_TEST_DATA.sql")
    print(f"\n[3단계] 테스트 데이터 주입 ({dml_file})...")
    with open(dml_file, "r", encoding="utf-8") as f:
        dml_content = f.read()

    dml_statements = split_sql_statements(dml_content)
    print(f"  - 총 {len(dml_statements)}개 DML 문장 실행 예정")
    for idx, stmt in enumerate(dml_statements, 1):
        if stmt.upper() == "COMMIT":
            conn.commit()
            print(f"  [{idx:02d}/{len(dml_statements):02d}] COMMIT -> OK")
            continue
        try:
            cursor.execute(stmt)
            print(f"  [{idx:02d}/{len(dml_statements):02d}] INSERT -> OK")
        except Exception as ex:
            print(f"  [{idx:02d}/{len(dml_statements):02d}] INSERT 실패:\n{stmt}\nError: {ex}")
            raise

    conn.commit()

    # 4. VERIFY RESULTS
    print("\n[4단계] DB 반영 결과 검증:")
    cursor.execute("SELECT table_name FROM user_tables ORDER BY table_name")
    tables = [row[0] for row in cursor.fetchall()]
    print(f"  생성된 테이블 목록: {tables}")

    print("\n  테이블별 데이터 건수:")
    for tbl in tables:
        cursor.execute(f"SELECT COUNT(*) FROM {tbl}")
        cnt = cursor.fetchone()[0]
        print(f"    - {tbl:15s}: {cnt:>3} 건")

    print("\n  [USERS] 조회:")
    cursor.execute("SELECT user_id, username, full_name, email, role, is_active FROM USERS ORDER BY user_id")
    for r in cursor.fetchall():
        print(f"    User #{r[0]}: ID={r[1]}, Name={r[2]}, Email={r[3]}, Role={r[4]}, Active={r[5]}")

    print("\n  [CATEGORIES] 조회:")
    cursor.execute("SELECT category_id, category_name, sort_order FROM CATEGORIES ORDER BY sort_order")
    for r in cursor.fetchall():
        print(f"    Category #{r[0]}: Name={r[1]}, Sort={r[2]}")

    print("\n  [PRODUCTS] 샘플 (상위 5개):")
    cursor.execute("SELECT product_id, product_code, product_name, unit_price, stock_quantity FROM PRODUCTS WHERE ROWNUM <= 5 ORDER BY product_id")
    for r in cursor.fetchall():
        print(f"    Product #{r[0]}: [{r[1]}] {r[2]} | {r[3]:,}원 | 재고: {r[4]}")

    print("\n  [ORDERS & ORDER_ITEMS] 조인 확인:")
    cursor.execute("""
        SELECT o.order_no, u.username, u.full_name, o.total_amount, o.order_status, COUNT(i.order_item_id) as item_count
        FROM ORDERS o
        JOIN USERS u ON o.user_id = u.user_id
        LEFT JOIN ORDER_ITEMS i ON o.order_id = i.order_id
        GROUP BY o.order_no, u.username, u.full_name, o.total_amount, o.order_status
        ORDER BY o.order_no
    """)
    for r in cursor.fetchall():
        print(f"    Order: {r[0]} | 주문자: {r[2]}({r[1]}) | 금액: {r[3]:,}원 | 상태: {r[4]} | 품목수: {r[5]}")

    cursor.close()
    conn.close()
    print("\n" + "=" * 60)
    print("DB DDL 및 테스트 데이터 반영 완료!")
    print("=" * 60)

if __name__ == "__main__":
    run()
