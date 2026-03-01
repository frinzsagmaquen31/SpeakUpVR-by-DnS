using System;

public sealed class DiscreteHMM2
{
    public const int Fluent = 0;
    public const int Stutter = 1;

    public int NumObs { get; }

    public float[] Pi = new float[2];
    public float[,] A = new float[2, 2];
    public float[,] B; // [state, obs]

    public DiscreteHMM2(int numObs)
    {
        if (numObs < 2) throw new ArgumentException("numObs must be >= 2");
        NumObs = numObs;
        B = new float[2, numObs];
    }

    public int[] Viterbi(int[] obs, out float logProb)
    {
        logProb = float.NegativeInfinity;
        if (obs == null || obs.Length == 0) return Array.Empty<int>();

        int T = obs.Length;
        float[,] delta = new float[T, 2];
        int[,] psi = new int[T, 2];

        // init
        for (int s = 0; s < 2; s++)
        {
            delta[0, s] = SafeLog(Pi[s]) + SafeLog(B[s, obs[0]]);
            psi[0, s] = 0;
        }

        // recursion
        for (int t = 1; t < T; t++)
        {
            int o = obs[t];

            for (int s = 0; s < 2; s++)
            {
                float best = delta[t - 1, 0] + SafeLog(A[0, s]);
                int arg = 0;

                float cand = delta[t - 1, 1] + SafeLog(A[1, s]);
                if (cand > best) { best = cand; arg = 1; }

                delta[t, s] = best + SafeLog(B[s, o]);
                psi[t, s] = arg;
            }
        }

        // terminate
        int last = (delta[T - 1, 1] > delta[T - 1, 0]) ? 1 : 0;
        logProb = delta[T - 1, last];

        // backtrack
        int[] path = new int[T];
        path[T - 1] = last;
        for (int t = T - 2; t >= 0; t--)
            path[t] = psi[t + 1, path[t + 1]];

        return path;
    }

    private static float SafeLog(float p)
    {
        const float eps = 1e-12f;
        if (p < eps) p = eps;
        return (float)Math.Log(p);
    }
}
