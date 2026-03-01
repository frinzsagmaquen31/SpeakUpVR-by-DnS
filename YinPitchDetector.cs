using System;

public sealed class YinPitchDetector
{
    private readonly int _sampleRate;
    private readonly int _bufferSize;
    private readonly float[] _diff;
    private readonly float[] _cmnd;

    public YinPitchDetector(int sampleRate, int bufferSize)
    {
        if (bufferSize < 128) throw new ArgumentException("bufferSize too small");
        _sampleRate = sampleRate;
        _bufferSize = bufferSize;

        int maxTau = bufferSize / 2;
        _diff = new float[maxTau + 1];
        _cmnd = new float[maxTau + 1];
    }

    // "Real" YIN: Difference function + CMND + threshold + parabolic refinement
    public bool TryGetPitch(
        float[] buffer,
        float minHz,
        float maxHz,
        float yinThreshold,
        out float pitchHz,
        out float confidence)
    {
        pitchHz = 0f;
        confidence = 0f;

        if (buffer == null || buffer.Length != _bufferSize) return false;
        if (minHz <= 0 || maxHz <= 0 || maxHz <= minHz) return false;

        int tauMin = (int)Math.Max(2, Math.Floor(_sampleRate / maxHz));
        int tauMax = (int)Math.Min(_diff.Length - 1, Math.Floor(_sampleRate / minHz));
        if (tauMax <= tauMin) return false;

        // Remove DC offset
        float mean = 0f;
        for (int i = 0; i < _bufferSize; i++) mean += buffer[i];
        mean /= _bufferSize;

        // Difference function d(tau)
        for (int tau = tauMin; tau <= tauMax; tau++)
        {
            float sum = 0f;
            int limit = _bufferSize - tau;
            for (int i = 0; i < limit; i++)
            {
                float a = buffer[i] - mean;
                float b = buffer[i + tau] - mean;
                float d = a - b;
                sum += d * d;
            }
            _diff[tau] = sum;
        }

        // Cumulative Mean Normalized Difference (CMND)
        _cmnd[0] = 1f;
        float runningSum = 0f;

        for (int tau = 1; tau <= tauMax; tau++)
        {
            runningSum += _diff[tau];
            _cmnd[tau] = (runningSum > 0f) ? (_diff[tau] * tau / runningSum) : 1f;
        }

        // Absolute threshold: first dip below threshold, then local minimum
        int tauEstimate = -1;
        for (int tau = tauMin; tau <= tauMax; tau++)
        {
            if (_cmnd[tau] < yinThreshold)
            {
                while (tau + 1 <= tauMax && _cmnd[tau + 1] < _cmnd[tau]) tau++;
                tauEstimate = tau;
                break;
            }
        }

        if (tauEstimate < 0) return false;

        // Parabolic interpolation around tauEstimate
        float betterTau = tauEstimate;
        if (tauEstimate > 1 && tauEstimate < tauMax)
        {
            float x0 = _cmnd[tauEstimate - 1];
            float x1 = _cmnd[tauEstimate];
            float x2 = _cmnd[tauEstimate + 1];
            float denom = (x0 + x2 - 2f * x1);
            if (Math.Abs(denom) > 1e-9f)
            {
                betterTau = tauEstimate + (x0 - x2) / (2f * denom);
            }
        }

        pitchHz = _sampleRate / betterTau;

        // Confidence (simple & common): 1 - CMND at tauEstimate
        confidence = Clamp01(1f - _cmnd[tauEstimate]);

        if (pitchHz < minHz || pitchHz > maxHz) return false;
        return true;
    }

    private static float Clamp01(float x)
        => (x < 0f) ? 0f : (x > 1f) ? 1f : x;
}