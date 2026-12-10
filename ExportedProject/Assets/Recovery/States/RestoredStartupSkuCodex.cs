using System;
using System.Collections.Generic;
using Core.SKUData;

namespace GGT.Recovery.States
{
    public static class RestoredStartupSkuCodex
    {
        [Restores("Core.SKUData.SKUDataSetup", "GetStartingSKUFromCommandLine")]
        public static SKUDataSetup FromCommandLine(List<SKUDataSetup> skus) => Match(skus, "skudata_");

        public static SKUDataSetup Match(List<SKUDataSetup> skus, string assetNamePrefix)
        {
            const string option = "-startupsku=";
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                string lower = arg.ToLower();
                if (!lower.Contains(option)) continue;
                string suffix = lower.Substring(option.Length);
                if (suffix.Length == 0) continue;
                string expected = assetNamePrefix + suffix;
                foreach (var sku in skus)
                    if (sku.name.ToLower() == expected) return sku;
            }
            return null;
        }
    }
}
