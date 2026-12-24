using System.Text.RegularExpressions;

namespace RustDeskHop.Updates
{
    // A version as used in release tags, ordered so that 0.1.1-beta.9 < 0.1.1-beta.10 < 0.1.1.
    internal sealed partial record ReleaseVersion : IComparable<ReleaseVersion>
    {
        #region Constants and Fields
        private readonly int[] _numbers;
        private readonly string[] _prerelease;
        #endregion

        #region Constructors and Destructors
        private ReleaseVersion(string text, int[] numbers, string[] prerelease)
        {
            Text = text;
            _numbers = numbers;
            _prerelease = prerelease;
        }
        #endregion

        #region Properties and Indexers
        internal string Text { get; }
        internal bool IsPrerelease => _prerelease.Length > 0;
        #endregion

        #region Methods
        internal static ReleaseVersion? Parse(string? text)
        {
            Match match = Pattern().Match(text ?? "");
            if (!match.Success)
                return null;

            string[] parts = [match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value];
            int[] numbers = new int[3];
            for (int index = 0; index < numbers.Length; index++)
            {
                if (!int.TryParse(parts[index], out numbers[index]))
                    return null;
            }
            string prerelease = match.Groups[4].Value;
            return new ReleaseVersion(string.Join('.', numbers) + (prerelease.Length > 0 ? "-" + prerelease : ""),
                                      numbers,
                                      prerelease.Length > 0 ? prerelease.Split('.') : []
                                     );
        }

        public int CompareTo(ReleaseVersion? other)
        {
            if (other is null)
                return 1;

            for (int index = 0; index < _numbers.Length; index++)
            {
                if (_numbers[index] != other._numbers[index])
                    return _numbers[index].CompareTo(other._numbers[index]);
            }
            if (IsPrerelease != other.IsPrerelease)
                return IsPrerelease ? -1 : 1;

            for (int index = 0; index < Math.Min(_prerelease.Length, other._prerelease.Length); index++)
            {
                bool number = int.TryParse(_prerelease[index], out int mine);
                bool otherNumber = int.TryParse(other._prerelease[index], out int theirs);
                int order = number && otherNumber ? mine.CompareTo(theirs)
                    : number != otherNumber ? number ? -1 : 1
                    : string.CompareOrdinal(_prerelease[index], other._prerelease[index]);
                if (order != 0)
                    return order;
            }
            return _prerelease.Length.CompareTo(other._prerelease.Length);
        }

        public bool Equals(ReleaseVersion? other) => CompareTo(other) == 0;
        public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);
        public override string ToString() => Text;

        // Build details after a plus sign are not part of the order.
        [GeneratedRegex(@"^v?(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?(?:\+.*)?$", RegexOptions.CultureInvariant)]
        private static partial Regex Pattern();
        #endregion
    }
}
