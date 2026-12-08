using System.Collections.Generic;
using UnityEngine;

public class Reel<T>
{
    // Private copies of the config data: the shared config assets are never modified
    private readonly T[] symbols;
    private readonly float[] baseWeights;
    private readonly float[] weights;
    public bool Locked = false;
    public T LastResult;

    public Reel(WeightedEntry<T>[] entryArray)
    {
        int count = entryArray.Length;
        symbols = new T[count];
        baseWeights = new float[count];
        weights = new float[count];
        for (int i = 0; i < count; i++)
        {
            symbols[i] = entryArray[i].Symbol;
            baseWeights[i] = entryArray[i].Weight;
            weights[i] = entryArray[i].Weight;
        }
    }

    public T Spin()
    {
        if (Locked) return LastResult;

        float total = 0f;
        foreach (var w in weights) total += w;

        float roll = Random.Range(0f, total);
        float cumulative = 0f;

        for (int i = 0; i < symbols.Length; i++)
        {
            cumulative += weights[i];
            if (weights[i] > 0f && roll <= cumulative)
            {
                LastResult = symbols[i];
                return LastResult;
            }
        }

        LastResult = symbols[symbols.Length - 1];
        return LastResult;
    }

    //Redistributes delta proportionally
    public void AdjustWeight(T symbol, float delta)
    {
        int targetIndex = -1;
        for (int i = 0; i < symbols.Length; i++)
        {
            if (EqualityComparer<T>.Default.Equals(symbols[i], symbol))
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex == -1) return;

        // Others absorb the opposite change evenly. They never go below 0, any shortfall is
        // passed on to the others that still have weight, so the reel total stays constant.
        float applied = Mathf.Max(delta, -weights[targetIndex]);
        weights[targetIndex] += applied;
        float remaining = -applied;

        for (int pass = 0; pass < symbols.Length && Mathf.Abs(remaining) > 0.0001f; pass++)
        {
            int count = 0;
            for (int i = 0; i < symbols.Length; i++)
                if (i != targetIndex && !IsExempt(symbols[i]) && (remaining > 0f || weights[i] > 0f)) count++;
            if (count == 0) break;

            float share = remaining / count;
            remaining = 0f;
            for (int i = 0; i < symbols.Length; i++)
            {
                if (i == targetIndex || IsExempt(symbols[i])) continue;
                if (share < 0f && weights[i] <= 0f) continue;
                float next = weights[i] + share;
                if (next < 0f) { remaining += next; next = 0f; }
                weights[i] = next;
            }
        }

        // Nobody else could absorb it: give the leftover back so the total never changes
        if (remaining < -0.0001f) weights[targetIndex] += remaining;
    }

    private static bool IsExempt(T symbol) => symbol is ModifierSymbol m && m.OneShot;

    // Read-only views used by UI (party panel, tooltips)
    public int Count => symbols.Length;
    public T SymbolAt(int i) => symbols[i];
    public float WeightAt(int i) => weights[i];
    public float BaseWeightAt(int i) => baseWeights[i];

    public float TotalWeight
    {
        get
        {
            float total = 0f;
            foreach (var w in weights) total += w;
            return total;
        }
    }

    public float[] SnapshotWeights() => (float[])weights.Clone();

    // Ignored when null or when the reel layout changed since the weights were saved
    public void ApplyWeights(float[] saved)
    {
        if (saved == null || saved.Length != weights.Length) return;
        System.Array.Copy(saved, weights, weights.Length);
    }

    public void ResetToOriginalWeights()
    {
        System.Array.Copy(baseWeights, weights, weights.Length);
    }
}