using UnityEngine;

public class CIdle : MonoBehaviour
{
    #region 인스펙터
    [Header("대기모션 할 트랜스폼")]
    [SerializeField] private Transform _tr;
    [SerializeField] private float _idleSpeed = 0.1f;
    #endregion

    #region 내부 변수
    private float _randomIdle;
    private Vector3 _startScale;
    private bool _isIdle = true;
    #endregion

    #region 유니티 이벤트
    private void Awake()
    {
        if (_tr == null)
        {
            Debug.Log($"CIdle : 인스펙터 비어있음. 붙어있는 게임 오브젝트 트랜스폼으로 Idle 진행");
            _tr = gameObject.transform;
        }
        float randomRange = Random.Range(0.0f, _idleSpeed * 0.1f);
        _randomIdle = _idleSpeed - randomRange;
        _startScale = _tr.localScale;
    }

    private void Update()
    {
        if (!_isIdle)
        {
            return;
        }

        Vector3 scale = _tr.localScale;
        float y = _startScale.y + Mathf.PingPong(Time.time * 0.1f, _randomIdle);
        scale.y = y;
        _tr.localScale = scale;
    }

    #endregion

    #region public 메소드
    public void SetIdle(bool  isIdle)
    {
        _isIdle = isIdle;
    }
    #endregion
}
