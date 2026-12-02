import urllib.request
import urllib.error
import json
import sys
import os

# 테스트 계정 비밀번호는 환경변수로 주입합니다: ADMIN_PASSWORD, USER11_PASSWORD
ADMIN_PASSWORD = os.environ["ADMIN_PASSWORD"]
USER11_PASSWORD = os.environ["USER11_PASSWORD"]

def run_tests():
    print("=== 1. admin 로그인 테스트 ===")
    login_data = json.dumps({"username": "admin", "password": ADMIN_PASSWORD}).encode("utf-8")
    req = urllib.request.Request("http://localhost:5000/api/auth/login", data=login_data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True, "admin login failed"
        admin_token = res["data"]["token"]
        print(f"[성공] 로그인 성공: {res['data']['fullName']} ({res['data']['role']})")

    print("\n=== 2. user11 로그인 테스트 ===")
    login_data = json.dumps({"username": "user11", "password": USER11_PASSWORD}).encode("utf-8")
    req = urllib.request.Request("http://localhost:5000/api/auth/login", data=login_data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True, "user11 login failed"
        user_token = res["data"]["token"]
        print(f"[성공] 로그인 성공: {res['data']['fullName']} ({res['data']['role']})")

    print("\n=== 3-1. 미인증 게시글 목록 조회 차단 검증 (GET /api/posts) ===")
    req_unauth_posts = urllib.request.Request("http://localhost:5000/api/posts")
    try:
        with urllib.request.urlopen(req_unauth_posts) as resp:
            raise AssertionError("미인증 상태인데 목록 조회가 401 없이 성공함!")
    except urllib.error.HTTPError as e:
        assert e.code == 401, f"예상 응답코드 401이나 {e.code} 반환됨"
        print(f"[성공] 로그인 없이 게시글 목록 조회 차단 완료 (HTTP {e.code} Unauthorized)")

    print("\n=== 3-2. 로그인 인증 후 게시글 목록 조회 (GET /api/posts) ===")
    req = urllib.request.Request(
        "http://localhost:5000/api/posts",
        headers={"Authorization": f"Bearer {user_token}"}
    )
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True
        posts = res["data"]
        print(f"[성공] 총 {len(posts)}건의 게시글 조회 완료")
        for p in posts[:2]:
            print(f" - [{p['postId']}] {p['title']} (작성자: {p['authorName']}, 조회수: {p['viewCount']})")

    target_id = posts[0]["postId"]
    initial_views = posts[0]["viewCount"]

    print(f"\n=== 4-1. 미인증 게시글 상세 조회 차단 검증 (GET /api/posts/{target_id}) ===")
    req_unauth = urllib.request.Request(f"http://localhost:5000/api/posts/{target_id}")
    try:
        with urllib.request.urlopen(req_unauth) as resp:
            raise AssertionError("미인증 상태인데 401 에러 없이 접근 성공함!")
    except urllib.error.HTTPError as e:
        assert e.code == 401, f"예상 응답코드 401이나 {e.code} 반환됨"
        print(f"[성공] 로그인 없이 상세 조회 차단 완료 (HTTP {e.code} Unauthorized)")

    print(f"\n=== 4-2. 로그인 인증 후 게시글 상세 조회 (GET /api/posts/{target_id}) - 조회수 증가 확인 ===")
    req_auth = urllib.request.Request(
        f"http://localhost:5000/api/posts/{target_id}",
        headers={"Authorization": f"Bearer {user_token}"}
    )
    with urllib.request.urlopen(req_auth) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True
        print(f"[성공] 인증 사용자 상세 조회 완료: '{res['data']['title']}'")
        print(f" - 이전 조회수: {initial_views} -> 현재 조회수: {res['data']['viewCount']}")
        assert res["data"]["viewCount"] == initial_views + 1

    print("\n=== 5. 신규 게시글 등록 (POST /api/posts) ===")
    new_post_payload = json.dumps({
        "title": "WinForms & Web API 연동 실시간 검증 글",
        "content": "이 글은 자동화 테스트 및 WinForms 화면 표시를 위한 테스트 게시글입니다."
    }).encode("utf-8")
    req = urllib.request.Request(
        "http://localhost:5000/api/posts",
        data=new_post_payload,
        headers={"Content-Type": "application/json", "Authorization": f"Bearer {user_token}"}
    )
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True
        created_id = res["data"]["postId"]
        print(f"[성공] 새 게시글 생성 완료 (ID: {created_id}, 작성자: {res['data']['authorName']})")

    print(f"\n=== 6-1. 미인증 게시글 수정 차단 검증 (PUT /api/posts/{created_id}) ===")
    update_payload = json.dumps({
        "title": "미인증 수정 시도 글",
        "content": "인증 없이 수정 시도"
    }).encode("utf-8")
    req_unauth_put = urllib.request.Request(
        f"http://localhost:5000/api/posts/{created_id}",
        data=update_payload,
        headers={"Content-Type": "application/json"},
        method="PUT"
    )
    try:
        with urllib.request.urlopen(req_unauth_put) as resp:
            raise AssertionError("미인증 상태인데 수정 요청이 401 없이 성공함!")
    except urllib.error.HTTPError as e:
        assert e.code == 401, f"예상 응답코드 401이나 {e.code} 반환됨"
        print(f"[성공] 로그인 없이 게시글 수정 차단 완료 (HTTP {e.code} Unauthorized)")

    print(f"\n=== 6-2. 로그인 인증 후 게시글 수정 (PUT /api/posts/{created_id}) ===")
    update_payload = json.dumps({
        "title": "WinForms & Web API 연동 실시간 검증 글 [수정완료]",
        "content": "본문 내용이 수정되었습니다. UTF-8 한글 지원 정상 작동."
    }).encode("utf-8")
    req = urllib.request.Request(
        f"http://localhost:5000/api/posts/{created_id}",
        data=update_payload,
        headers={"Content-Type": "application/json", "Authorization": f"Bearer {user_token}"},
        method="PUT"
    )
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True
        print(f"[성공] 게시글 수정 완료: {res['data']['title']}")

    print(f"\n=== 7-1. 미인증 게시글 삭제 차단 검증 (DELETE /api/posts/{created_id}) ===")
    req_unauth_del = urllib.request.Request(
        f"http://localhost:5000/api/posts/{created_id}",
        method="DELETE"
    )
    try:
        with urllib.request.urlopen(req_unauth_del) as resp:
            raise AssertionError("미인증 상태인데 삭제 요청이 401 없이 성공함!")
    except urllib.error.HTTPError as e:
        assert e.code == 401, f"예상 응답코드 401이나 {e.code} 반환됨"
        print(f"[성공] 로그인 없이 게시글 삭제 차단 완료 (HTTP {e.code} Unauthorized)")

    print(f"\n=== 7-2. 로그인 인증 후 게시글 삭제 (DELETE /api/posts/{created_id}) ===")
    req = urllib.request.Request(
        f"http://localhost:5000/api/posts/{created_id}",
        headers={"Authorization": f"Bearer {user_token}"},
        method="DELETE"
    )
    with urllib.request.urlopen(req) as resp:
        res = json.loads(resp.read().decode("utf-8"))
        assert res["success"] is True
        print(f"[성공] 게시글 ID {created_id} 정상 삭제 완료")

    print("\n[SUCCESS] ALL API CRUD TESTS PASSED SUCCESSFULLY!")

if __name__ == "__main__":
    run_tests()
