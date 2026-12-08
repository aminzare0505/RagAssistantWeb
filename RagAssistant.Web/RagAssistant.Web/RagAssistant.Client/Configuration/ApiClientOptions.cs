using System;
using System.Collections.Generic;
using System.Text;

namespace RagAssistant.Client.Configuration ;

    public sealed class ApiClientOptions
    {
        public const string SectionName = "Api";

        public string BaseUrl { get; set; } = string.Empty;

        public int TimeoutSeconds { get; set; } = 100;
    }
