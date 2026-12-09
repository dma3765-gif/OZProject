# OZProject 코드 규칙

기준 파일: `Assets/Common/ScriptTemplate.cs` (팀 코드 규칙 템플릿, CP949 인코딩 — 읽을 때 `iconv -f CP949 -t UTF-8` 필요)

이 프로젝트에서 C# 코드를 작성·수정할 때는 **이 문서가 전역 CLAUDE.md 보다 우선**한다.
이 문서(템플릿)에 없는 항목은 전역 CLAUDE.md 의 팀 코딩 컨벤션 / Unity 스타일을 따른다.

## 1. 명명 규칙
| 대상 | 규칙 | 예시 |
|---|---|---|
| 클래스 | `C` + PascalCase (템플릿에 명시 없음 → 전역 규칙) | `CGameManager` |
| 추상 베이스 클래스 | `Base` 접미사 | `CSampleManagerBase` |
| enum | `E` + PascalCase, 항목은 PascalCase | `EGameState.Playing` |
| interface | `I` + PascalCase | `IDamageable` |
| **상수** | **PascalCase** (템플릿 규칙, 클래스 최상단) | `MaxBillCount`, `MaxMoveSpeed` |
| 인스펙터 변수 / 내부 변수 | 모두 `_camelCase` 로 통일 | `_moveSpeed`, `_money` |
| 프로퍼티 / 메서드 | PascalCase | `Money`, `PayBill()` |
| 이벤트 | `On` + 발생 의미가 명확한 이름 | `OnGameOver`, `OnMoneyChanged` |
| 매개변수 | camelCase (소문자 시작) | `damage` |

- 반복 사용하거나 의미가 중요한 값(매직 넘버)은 상수/변수로 분리한다.

## 2. 클래스 내부 region 순서
아래 순서와 region 이름을 그대로 사용한다. 해당 내용이 없으면 region 을 생략한다.

```csharp
#region 상수
#region 싱글톤
#region 속성
#region 이벤트          // public event Action ...
#region 인스펙터
#region 내부 변수
#region 이벤트          // Unity 생명주기 메서드
#region 커스텀 메소드 (Public)
#region 커스텀 메소드 (Private)
```
- 파일 단위 enum / interface / 추상 클래스는 `#region Enum`, `#region 인터페이스 예시`, `#region 추상 클래스 예시` 처럼 클래스 밖에서 region 으로 묶는다.
- 베이스 클래스 내부 공용 메서드는 `#region 공용 메소드`.

## 3. 생명주기 메서드 작성 순서
`Awake → OnEnable → Start → Update → FixedUpdate → LateUpdate → OnDisable → OnDestroy → 기타`
- 이벤트 구독은 `OnEnable`, 해제는 `OnDisable` 에서 짝으로.

## 4. 접근 제한 / 프로퍼티
- 인스펙터 변수는 `[SerializeField] private` + 기본값. 기능별로 `[Header("이동 설정")]` 처럼 Header 로 묶는다.
- public 필드 직접 노출은 지양. 외부 접근이 실제로 필요할 때만 public 을 고려한다.
- **외부 읽기는 프로퍼티, 변경은 기능을 가진 public 메서드로 제공**한다.
  ```csharp
  public int Money => _money;      // 읽기 전용 프로퍼티

  public void PayBill() { ... }    // 값 변경은 의미 있는 메서드로
  ```
- 싱글톤 내부 값도 `Instance.Money` 처럼 프로퍼티로 읽는다.

## 5. 싱글톤
- 여러 시스템이 접근하는 **단일 Manager** 에만 사용 (GameManager, AudioManager, MoneyManager, 필요 시 UIManager).
- 그 외 시스템에 추가할 때는 팀원과 상의. 모든 클래스에 무분별하게 적용하지 않는다.
- 패턴:
  ```csharp
  public static CGameManager Instance { get; private set; }

  private void Awake()
  {
  	if (Instance != null && Instance != this)
  	{
  		Destroy(gameObject);
  		return;
  	}

  	Instance = this;
  }

  private void OnDestroy()
  {
  	if (Instance == this)
  	{
  		Instance = null;
  	}
  }
  ```
  - ⚠ 템플릿 원본 `Awake()` 에는 `Instance = this;` 가 빠져 있다 → 새 코드에서는 반드시 넣는다.

## 6. 주석
- enum, enum 항목, interface, class, **모든 메서드(private·생명주기 포함)** 에 `/// <summary>` 를 단다.
- public 함수 summary 에는 작성자 이름을 붙인다: `설명 / 작성자 이름` (작성자 이름은 그때그때 사용자에게 확인).
- 필드 그룹 / region 상단에는 `//` 한국어 설명 주석.
- 상속/추상화: 종류별 차이만 `abstract` / `virtual` 로 재정의하게 하고, 강제할 동작은 `abstract`, 공통 처리 후 재정의 가능한 동작은 `virtual`.
- TODO / 메모 / 전달 주석 형식은 전역 규칙(`// TODO : 내용 / 이름`, `//ㅁㅁ :`, `//→← :`)을 따른다.

## 7. 서식
- 중괄호는 Allman (새 줄), 한 줄 if 도 중괄호 생략 금지.
- 가드절(early return) 우선:
  ```csharp
  if (_state != EGameState.Playing || _paidBillCount >= MaxBillCount || _money < _billAmount)
  {
  	return;
  }
  ```
- 이벤트 호출은 `OnXxx?.Invoke(...)`.
- 값 초기화 시 `Mathf.Max` 등으로 인스펙터 값 범위 보정.
- 들여쓰기: 전역 규칙대로 **Tab** (템플릿 파일은 공백 4칸으로 저장되어 있음 — 팀 합의 필요).
- 새 파일은 **UTF-8** 로 저장 (템플릿은 CP949 라 한글이 깨질 수 있음).

## 8. 폴더
- 공용 스크립트(템플릿 등)는 `Assets/Common/`, 개인 작업은 `Assets/Workspace/<이름>/{Scripts,Prefabs,SO}/`.
