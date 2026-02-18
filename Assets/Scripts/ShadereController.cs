using UnityEngine;
using R3;
using System;
using System.Collections;

public class ShaderController : MonoBehaviour
{
    [SerializeField] float dissolveDelay = 0.5f;
    [SerializeField] float dissolveDuration = 1.5f;

    IDisposable dis;
    Coroutine dissolveCoroutine;

    void OnEnable()
    {
        dis = EventBus.OnSlice().Subscribe(x => OnSlice(x))
                                .AddTo(this);
    }

    void OnDisable()
    {
        dis.Dispose();
    }

    void OnSlice(SliceInfo e)
    {
        Debug.Log("Slice Shader");
        Shader.SetGlobalVector("_LinePointA",   new Vector4(e.PointA.x, e.PointA.y, 0, 0));
        Shader.SetGlobalVector("_LinePointB",   new Vector4(e.PointB.x, e.PointB.y, 0, 0));
        Shader.SetGlobalFloat ("_SwapLeft",     e.KeepLeft ? 1f : 0f);
        Shader.SetGlobalFloat ("_SwapProgress", 1f); // 즉시 완전 스왑

        if(dissolveCoroutine != null) StopCoroutine(dissolveCoroutine);
        dissolveCoroutine = StartCoroutine(DissolveBack());
    }

    IEnumerator DissolveBack()
    {
        // 잠시 스왑 상태 유지
        yield return new WaitForSeconds(dissolveDelay);

        // 1 → 0 으로 서서히 감소
        float elapsed = 0f;
        while(elapsed < dissolveDuration)
        {
            elapsed += Time.deltaTime;

            Shader.SetGlobalFloat("_SwapProgress", 1 - elapsed / dissolveDuration);
            yield return null;
        }

        Shader.SetGlobalFloat("_SwapProgress", 0f);
    }
}