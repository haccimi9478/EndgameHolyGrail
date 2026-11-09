namespace HGW.Core
{
    public readonly struct RuleResult
    {
        public bool IsValid { get; }
        public string Code { get; }
        public string Message { get; }
        public int Score { get; }

        private RuleResult(bool isValid, string code, string message, int score)
        {
            IsValid = isValid;
            Code = code;
            Message = message;
            Score = score;
        }

        public static RuleResult Pass(int score, string message) =>
            new RuleResult(true, "ok", message, score);

        public static RuleResult Fail(string code, string message) =>
            new RuleResult(false, code, message, 0);
    }
}
