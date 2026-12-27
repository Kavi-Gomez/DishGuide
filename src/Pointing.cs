using System;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace DishGuide
{
    internal static class Assets
    {
        public static Stream Open(string name)
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null) throw new InvalidDataException("Missing " + name);
            return stream;
        }
    }

    // Ellipsoidal observer, geostationary spacecraft. Distances are in kilometres.
    internal sealed class Pointing
    {
        internal const double Rad = Math.PI / 180.0;
        internal const double Slot = 45.1;
        internal readonly double MapAzimuth, Magnetic, Elevation, Declination, RearSkew;
        internal readonly bool HasMagnetic;
        private static readonly double[,,] coefficients = ReadCoefficients();

        internal static double Year(DateTime time)
        {
            return time.Year + (time.DayOfYear - 1 + time.TimeOfDay.TotalDays) /
                (DateTime.IsLeapYear(time.Year) ? 366.0 : 365.0);
        }

        internal Pointing(double lat, double lon, double year)
        {
            const double e2 = 0.00669437999014;
            double p = lat * Rad, d = (Slot - lon) * Rad;
            // Linear polarization. Clockwise positive from behind the reflector.
            RearSkew = Math.Atan2(-Math.Sin(d),Math.Tan(p)) / Rad;
            double s = Math.Sin(p), c = Math.Cos(p);
            double n = 6378.137 / Math.Sqrt(1 - e2 * s * s);
            double x = n * c, z = n * (1 - e2) * s;
            // Rotate the Earth's axes to place the observer on the x-z plane.
            // The satellite longitude is now relative to the observer (d).
            double east = 42164 * Math.Sin(d), u = 42164 * Math.Cos(d) - x;
            double north = -u * s - z * c, up = u * c - z * s;
            MapAzimuth = (Math.Atan2(east, north) / Rad + 360) % 360;
            Elevation = Math.Atan2(up, Math.Sqrt(east * east + north * north)) / Rad;
            // Geometry remains useful after the model expires. Never extrapolate the compass reading.
            HasMagnetic = year >= 2025 && year < 2030;
            if (!HasMagnetic) { Magnetic = Declination = double.NaN; return; }

            // Central differences of the magnetic scalar potential along local north and east.
            const double h = 0.01;
            double l = lon * Rad;
            double bn = Potential(x + h*s, 0, z - h*c, l, year) - Potential(x - h*s, 0, z + h*c, l, year);
            double be = Potential(x, -h, z, l, year) - Potential(x, h, z, l, year);
            Declination = Math.Atan2(be, bn) / Rad;
            // East-positive declination shifts the compass zero clockwise on a north-up map.
            Magnetic = (MapAzimuth - Declination + 360) % 360;
        }

        private static double[,,] ReadCoefficients()
        {
            var a = new double[13,13,4];
            using (var reader = new StreamReader(Assets.Open("WMM2025.COF")))
            {
                if (!reader.ReadLine().Contains("WMM-2025")) throw new InvalidDataException();
                for (int n = 1; n <= 12; n++)
                for (int m = 0; m <= n; m++)
                {
                    string[] row = reader.ReadLine().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (row.Length != 6 || int.Parse(row[0]) != n || int.Parse(row[1]) != m)
                        throw new InvalidDataException("Invalid WMM coefficients.");
                    for (int k = 0; k < 4; k++) a[n,m,k] = double.Parse(row[k+2], CultureInfo.InvariantCulture);
                }
            }
            return a;
        }

        // WMM2025 spherical harmonics with Schmidt quasi-normalization.
        private static double Potential(double x, double y, double z, double longitude, double year)
        {
            double xy = Math.Sqrt(x*x+y*y), r = Math.Sqrt(xy*xy+z*z);
            double a = 6371.2 / r, t = z / r, s = xy / r, l = longitude + Math.Atan2(y,x);
            double[,] p = new double[13,13];
            p[0,0] = 1;
            double sum = 0, dt = year - 2025;
            for (int n = 1; n <= 12; n++)
            for (int m = 0; m <= n; m++)
            {
                p[n,m] = n == m ? (2*n-1)*s*p[n-1,m-1] :
                    ((2*n-1)*t*p[n-1,m] - (n < 2 ? 0 : (n+m-1)*p[n-2,m])) / (n-m);
                double f = m == 0 ? 1 : 2;
                for (int i = n-m+1; i <= n+m; i++) f /= i;
                double g = coefficients[n,m,0] + dt * coefficients[n,m,2];
                double b = coefficients[n,m,1] + dt * coefficients[n,m,3];
                sum += Math.Pow(a,n+1) * Math.Sqrt(f) * p[n,m] *
                    (g * Math.Cos(m*l) + b * Math.Sin(m*l));
            }
            return 6371.2 * sum;
        }
    }
}
