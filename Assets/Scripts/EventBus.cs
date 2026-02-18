using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

public class SliceInfo
{
    public Vector2 PointA, PointB;
    public bool KeepLeft; // true면 직선 왼쪽을 유지, false면 오른쪽 유지

    public SliceInfo(Vector2 a, Vector2 b, bool keepLeft)
    {
        PointA = a;
        PointB = b;
        KeepLeft = keepLeft;
    }
}

public class EventBus
{
    private static readonly Subject<string> eventBus = new();

    public static void Publish(string key) => eventBus.OnNext(key);

    public static Observable<string> OnEvent(string key)
    {
        return eventBus.Where(k => k == key);
    }

    
    private static readonly Subject<SliceInfo> sliceEventBus = new();

    public static void Slice(SliceInfo info) => sliceEventBus.OnNext(info);

    public static Observable<SliceInfo> OnSlice()
    {
        return sliceEventBus.AsObservable();
    }
}
