using System.Collections.Generic;

namespace HGW.Story
{
    public readonly struct CampaignEnding
    {
        public string Id { get; }
        public string Title { get; }
        public string Summary { get; }

        public CampaignEnding(string id, string title, string summary)
        {
            Id = id;
            Title = title;
            Summary = summary;
        }
    }

    public static class CampaignEndingResolver
    {
        public static CampaignEnding Resolve(ISet<string> flags)
        {
            var sealedGrail = flags != null && flags.Contains("grail_sealed");
            var knowsTruth = flags != null && flags.Contains("clock_truth");

            if (sealedGrail && knowsTruth)
            {
                return new CampaignEnding(
                    "cycle_breaker",
                    "断轮者",
                    "你带着钟楼少女的记忆封存圣杯，下一轮不再重演同一场牺牲。");
            }

            if (sealedGrail)
            {
                return new CampaignEnding(
                    "wisher",
                    "许愿者",
                    "圣杯被暂时封住，但被抹去的记忆仍在灰烬中等待下一次回应。");
            }

            if (knowsTruth)
            {
                return new CampaignEnding(
                    "covenant",
                    "共契者",
                    "你保住了真相，却没有封住圣杯；新的契约从废墟之下开始生长。");
            }

            return new CampaignEnding(
                "endless_night",
                "无尽夜",
                "真相与圣杯都失去控制。灰烬城进入下一次循环，而你不再记得原因。");
        }
    }
}
