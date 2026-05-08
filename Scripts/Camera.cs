using Fusion;
using UnityEngine;
using System.Collections;

public class CameraFollow : MonoBehaviour
{
    private Transform _target;
    private Vector3 _offset;

    void Start()
    {
        // Bắt đầu coroutine chờ player spawn
        StartCoroutine(FindPlayerRoutine());
    }

    IEnumerator FindPlayerRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        // Tìm player
        var players = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        foreach (var p in players)
        {
            if (p != null && p.HasStateAuthority)
            {
                _target = p.transform;
                // Lưu khoảng cách ban đầu giữa camera và player
                _offset = transform.position - _target.position;
                Debug.Log("Đã tìm thấy player và gán camera!");
                break;
            }
        }

        if (_target == null)
        {
            yield return new WaitForSeconds(0.3f);
            StartCoroutine(FindPlayerRoutine());
        }
    }

    void LateUpdate()
    {
        if (_target != null)
        {
            transform.position = _target.position + _offset;
        }
    }
}