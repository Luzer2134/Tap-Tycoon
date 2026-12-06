using System.Globalization;

public static class NumFormat
{
    private static readonly string[] Suffix = { "", "K", "M", "B", "T", "Qa", "Qi" };

    public static string Short(long value)
    {
        if (value < 0) return "-" + Short(-value);
        if (value < 10000) return value.ToString(CultureInfo.InvariantCulture);

        double v = value;
        int i = 0;
        while (v >= 1000 && i < Suffix.Length - 1)
        {
            v /= 1000;
            i++;
        }

        double r = System.Math.Round(v, v >= 100 ? 0 : (v >= 10 ? 1 : 2));
        if (r >= 1000 && i < Suffix.Length - 1)
        {
            r /= 1000;
            i++;
        }

        string format = r >= 100 ? "0" : (r >= 10 ? "0.#" : "0.##");
        return r.ToString(format, CultureInfo.InvariantCulture) + Suffix[i];
    }
}
