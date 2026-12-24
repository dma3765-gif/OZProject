using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 자주 생기고 사라지는 연출 오브젝트(투사체 / 데미지 숫자 / 타격 불꽃 / 스킬 이펙트 등)를 모아 다시 쓰는 작은 풀.
/// ㄴ 만드는 방법만 밖에서 받고, 꺼내기 / 돌려놓기 / 씬이 바뀌었을 때 처리는 여기서 맡는다.
/// </summary>
public class CCodePool<T> where T : Component
{
    private readonly Stack<T> _items = new Stack<T>();
    private readonly string _rootName;
    private readonly Func<Transform, T> _create;
    private Transform _root;

    /// <summary>
    /// 모아 둘 부모 오브젝트 이름과, 부모를 받아 새로 하나 만드는 함수를 받는다.
    /// </summary>
    public CCodePool(string rootName, Func<Transform, T> create)
    {
        _rootName = rootName;
        _create = create;
    }

    /// <summary>
    /// 쉬고 있는 것을 꺼내고, 없으면 새로 만든다.
    /// </summary>
    public T Get()
    {
        while (_items.Count > 0)
        {
            T item = _items.Pop();

            // 씬이 바뀌면 풀에 있던 오브젝트가 파괴되어 있을 수 있다
            if (item != null)
            {
                return item;
            }
        }

        if (_root == null)
        {
            _root = new GameObject(_rootName).transform;
        }

        return _create(_root);
    }

    /// <summary>
    /// 끄고 풀에 돌려놓는다.
    /// </summary>
    public void Release(T item)
    {
        item.gameObject.SetActive(false);
        _items.Push(item);
    }
}