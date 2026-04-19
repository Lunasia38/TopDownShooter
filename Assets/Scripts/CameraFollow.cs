using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed;
    public Vector3 offset;
    public float pixelPerUnit = 16;

    private Vector3 smoothPosition;

    void Start()
    {
        smoothPosition = transform.position;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPos = target.position + offset;
        desiredPos.z = smoothPosition.z;
        smoothPosition = Vector3.Lerp(smoothPosition, desiredPos, smoothSpeed * Time.deltaTime);

        float pixelSize = 1f / pixelPerUnit;
        Vector3 snappedPos = smoothPosition;
        snappedPos.x = Mathf.Round(snappedPos.x / pixelSize) * pixelSize;
        snappedPos.y = Mathf.Round(snappedPos.y / pixelSize) * pixelSize;

        transform.position = snappedPos;
    }
}
