export interface DashboardPreset {
  name: string;
  code: string;
}

export const PRESETS: readonly DashboardPreset[] = [
  {
    name: "1. Overview: Filters, KPIs (Trend/Progress/Split/States), TimeSeries & Table",
    code: `root = Dashboard([filters, lead, trends, details])
$period = "30d"
$segment = "all"

filters = FilterBar([
  PeriodPicker($period, [{value: "7d", label: "7D"}, {value: "30d", label: "30D"}]),
  ChipFilter($segment, [{value: "all", label: "All segments"}, {value: "ent", label: "Enterprise"}], "Segment"),
  CompareToggle("Previous period", true)
])

lead = Section("Executive Summary", [
  Kpis([
    Kpi("MRR Revenue", k[$period][$segment].rev, "currency-compact", k[$period][$segment].revPrev, "up", "Includes renewals", Trend(t[$period].values, t[$period].previous)),
    Kpi("Quota Attainment", k[$period][$segment].quota, "percent", k[$period][$segment].quotaPrev, "up", "Target 100%", Progress(100)),
    Kpi("Channel Mix", k[$period][$segment].orders, "number", k[$period][$segment].ordersPrev, "up", "Direct / Partner / Self", Split(["Direct", "Partner", "Self-serve"], [52, 28, 20])),
    Kpi("API Uptime SLA", 99.94, "percent", 99.89, "up", "Last 10 intervals", States(["good", "good", "good", "warning", "good", "good", "good", "good", "good", "good"]))
  ])
], "Interactive PeriodPicker & ChipFilter update KPI numbers and series dynamically.")

trends = Section("Revenue & Composition", [
  Row([
    Card("Net Revenue Trend", [
      TimeSeries(
        t[$period].labels,
        [Series("Revenue", t[$period].values, t[$period].previous)],
        "area",
        "currency-compact",
        false,
        [Reference("Goal", 105000, "y")],
        "up",
        [Marker("v2.4 Launch", "Oct 19")],
        "smooth",
        $period == "30d" ? "Nov 2" : null
      )
    ], "two-thirds", "Solid actuals + dashed forecast segment"),
    Card("Revenue by Channel", [
      Donut(["Online", "Enterprise Sales", "Marketplace", "Partner"], [228000, 146000, 68000, 42000], "currency-compact", "Total MRR")
    ], "third", "Share breakdown")
  ])
])

details = Section("Account Health", [
  Row([
    Card("Top Accounts", [
      Table([
        Column("Account", ["Acme Global", "Northwind Co", "Globex Inc", "Initech"], "primary"),
        Column("ARR", [124000, 92000, 68500, 41200], "number", "currency-compact", null, "up", "sum"),
        Column("Trend", [[84, 88, 91, 96, 102, 124], [76, 80, 82, 85, 89, 92], [72, 70, 69, 68, 67, 68.5], [30, 34, 36, 38, 40, 41.2]], "sparkline"),
        Column("Health", ["good", "good", "warning", "good"], "badge", null, {"good": "good", "warning": "warning"})
      ], 10, true)
    ], "full")
  ])
])

k = {
  "7d": {
    "all": {rev: 112400, revPrev: 103800, quota: 94.2, quotaPrev: 89.5, orders: 1420, ordersPrev: 1310},
    "ent": {rev: 78600, revPrev: 71200, quota: 98.1, quotaPrev: 92.4, orders: 640, ordersPrev: 590}
  },
  "30d": {
    "all": {rev: 484000, revPrev: 441200, quota: 96.4, quotaPrev: 91.0, orders: 5890, ordersPrev: 5410},
    "ent": {rev: 318000, revPrev: 289000, quota: 101.2, quotaPrev: 94.6, orders: 2410, ordersPrev: 2190}
  }
}

t = {
  "7d": {
    labels: ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
    values: [94200, 96800, 99100, 102400, 106800, 109200, 112400],
    previous: [89000, 91200, 93500, 96100, 98400, 101000, 103800]
  },
  "30d": {
    labels: ["Oct 5", "Oct 12", "Oct 19", "Oct 26", "Nov 2"],
    values: [96000, 101500, 108400, 112000, 118500],
    previous: [91200, 95400, 99800, 104100, 108000]
  }
}`,
  },
  {
    name: "2. Comparison & Composition: Bars, Waterfall, Treemap, Dumbbell, Distribution, Intervals",
    code: `root = Dashboard([filters, overview, comparison, distributions, hierarchy])
$range = "q4"
$regionFilter = "all"
$teams = ["core", "ai"]

filters = FilterBar([
  DateRangeFilter($range, [{value: "q3", label: "Q3 2026"}, {value: "q4", label: "Q4 2026"}], "Quarter"),
  SelectFilter($regionFilter, [{value: "all", label: "Global"}, {value: "na", label: "North America"}], "Region"),
  MultiSelectFilter($teams, [{value: "core", label: "Core"}, {value: "ai", label: "AI"}, {value: "infra", label: "Infra"}], "Teams")
])

overview = Section("Single Metrics & Goals", [
  Row([
    Card("Net New ARR", [Stat(148200, "currency-compact", 121400, "up", "vs prior quarter")], "third"),
    Card("Q4 Pipeline Goal", [Goal("Booked Revenue", 1482000, 1800000, "currency-compact", 1550000, "up", 1320000)], "third"),
    Card("Unit Economics", [KeyValues([
      KeyValue("LTV / CAC", "4.8x", null, null, "up"),
      KeyValue("Gross Margin", 82.4, "percent", 79.8, "up"),
      KeyValue("Payback Months", 9.2, "number", 11.4, "down")
    ])], "third")
  ])
])

comparison = Section("Waterfall, Bars & Rankings", [
  Row([
    Card("MRR Bridge (Waterfall)", [
      Waterfall(["Start MRR", "New Logos", "Expansion", "Contraction", "Churn"], [420000, 48000, 29000, -11000, -16000], "currency-compact", "End MRR")
    ], "half"),
    Card("Product Mix (SegmentedBar + Bars)", [
      SegmentedBar(["Core SaaS", "AI Copilot", "Enterprise Support", "Add-ons"], [285000, 112000, 54000, 29000], "currency-compact"),
      Bars(["US East", "Europe", "APAC", "LATAM"], [Series("Actual", [198000, 142000, 96000, 48000], [174000, 129000, 81000, 44000])], "currency-compact", "horizontal")
    ], "half")
  ])
])

distributions = Section("Latency & Experiment Confidence", [
  Row([
    Card("API Latency Box Plot (Distribution)", [
      Distribution(["Auth", "Search", "Inference", "Webhook"], [12, 18, 45, 22], [24, 34, 82, 40], [38, 52, 118, 58], [58, 84, 165, 92], [110, 148, 290, 160], {type: "number", suffix: " ms"})
    ], "third"),
    Card("Deploy Speed Before/After (Dumbbell)", [
      Dumbbell(["Checkout", "Analytics", "Onboarding", "Reporting"], [42.0, 68.5, 31.2, 54.0], [18.4, 29.1, 14.8, 24.5], {type: "number", suffix: " s"}, "Before", "After", "down")
    ], "third"),
    Card("A/B Conversion Lift (Intervals)", [
      Intervals(["Hero CTA", "Pricing Grid", "Fast Checkout", "Trial Banner"], [4.8, 2.9, 6.2, -0.8], [2.4, 0.7, 4.1, -2.5], [7.2, 5.1, 8.3, 0.9], {type: "number", suffix: "%"}, 0, "Zero lift", "up")
    ], "third")
  ])
])

hierarchy = Section("Leaderboard & Portfolio Treemap", [
  Row([
    Card("Top Regions (Leaderboard)", [
      Leaderboard(["North America", "Western Europe", "East Asia", "Nordics", "ANZ"], [215000, 138000, 89000, 52000, 34000], "currency-compact", [192000, 126000, 74000, 49000, 31000], "up")
    ], "half"),
    Card("Cost Breakdown (Treemap)", [
      Treemap(["Compute", "Inference GPU", "Storage", "R&D", "Sales", "Support", "Marketing"], [64000, 92000, 28000, 145000, 118000, 44000, 79000], "currency-compact", null, ["Infra", "Infra", "Infra", "Org", "GTM", "Org", "GTM"])
    ], "half")
  ])
])`,
  },
  {
    name: "3. Flow, Cohorts, Heatmap, Scatter, SmallMultiples & StatusTimeline",
    code: `root = Dashboard([funnelSection, matrixSection, serviceSection])

funnelSection = Section("Conversion Funnel & User Flow", [
  Row([
    Card("Signup Funnel", [
      Funnel(["Visited", "Signed Up", "Activated", "Invited Team", "Paid"], [48000, 19200, 11520, 4608, 2140], "number", [44000, 17100, 9900, 3850, 1790], "funnel", null, "step")
    ], "half"),
    Card("Journey Paths (Sankey Flow)", [
      Flow(
        ["Organic", "Organic", "Paid Ads", "Paid Ads", "Docs", "Playground"],
        ["Docs", "Playground", "Playground", "Pricing", "Signup", "Signup"],
        [14200, 8400, 9600, 4200, 7800, 11400],
        "number"
      )
    ], "half")
  ])
])

matrixSection = Section("Retention Cohorts & Weekly Activity Heatmap", [
  Row([
    Card("Monthly Retention (Cohorts)", [
      Cohorts(
        ["Aug", "Aug", "Aug", "Aug", "Sep", "Sep", "Sep", "Oct", "Oct"],
        ["Month 0", "Month 1", "Month 2", "Month 3", "Month 0", "Month 1", "Month 2", "Month 0", "Month 1"],
        [100, 74, 62, 55, 100, 78, 67, 100, 81],
        [420, 420, 420, 420, 510, 510, 510, 615, 615],
        "percent",
        "percent",
        true
      )
    ], "half"),
    Card("Traffic Intensity (Heatmap)", [
      Heatmap(
        ["Mon", "Mon", "Mon", "Wed", "Wed", "Wed", "Fri", "Fri", "Fri"],
        ["09:00", "13:00", "17:00", "09:00", "13:00", "17:00", "09:00", "13:00", "17:00"],
        [140, 320, 210, 185, 410, 295, 160, 365, 240],
        "number",
        true,
        null,
        "count"
      )
    ], "half")
  ])
])

serviceSection = Section("Scatter, SmallMultiples & Service Uptime", [
  Row([
    Card("Latency vs Adoption (Scatter)", [
      Scatter(
        ["Checkout", "Search", "AI Chat", "Exports", "Reports", "Billing"],
        [42, 68, 135, 92, 54, 28],
        [88, 76, 94, 41, 63, 91],
        "p95 Latency (ms)",
        "Satisfaction (%)",
        {type: "number", suffix: " ms"},
        "percent",
        [120, 85, 210, 45, 70, 95],
        ["Core", "Core", "AI", "Batch", "Batch", "Core"],
        [Reference("Latency SLA", 100, "x")],
        "Requests (k)"
      )
    ], "third"),
    Card("Regional Requests (SmallMultiples)", [
      SmallMultiples(
        ["Mon", "Tue", "Wed", "Thu", "Fri"],
        [
          Series("US-East", [420, 460, 495, 510, 540]),
          Series("EU-West", [310, 330, 345, 360, 375]),
          Series("AP-South", [180, 205, 230, 250, 285])
        ],
        "area",
        "number",
        3
      )
    ], "third"),
    Card("Service Uptime (StatusTimeline)", [
      StatusTimeline(
        ["API Gateway", "API Gateway", "API Gateway", "API Gateway", "Auth", "Auth", "Auth", "Auth", "Workers", "Workers", "Workers", "Workers"],
        ["D-3", "D-2", "D-1", "Today", "D-3", "D-2", "D-1", "Today", "D-3", "D-2", "D-1", "Today"],
        ["good", "good", "warning", "good", "good", "good", "good", "good", "good", "bad", "warning", "good"]
      )
    ], "third")
  ])
])`,
  },
  {
    name: "4. Maps: GeoMap & PointMap (World & US)",
    code: `root = Dashboard([worldSection, usSection])

worldSection = Section("Global Footprint", [
  Row([
    Card("Revenue by Country (World GeoMap)", [
      GeoMap(
        "world",
        ["United States", "Germany", "United Kingdom", "Japan", "France", "Canada", "Brazil", "Australia"],
        [482000, 194000, 168000, 142000, 118000, 96000, 74000, 68000],
        "currency-compact",
        [435000, 178000, 151000, 129000, 112000, 88000, 62000, 64000],
        "up",
        8,
        "count"
      )
    ], "two-thirds"),
    Card("Global Hubs (PointMap)", [
      PointMap(
        "world",
        ["San Francisco", "New York", "London", "Frankfurt", "Tokyo", "Singapore", "Sydney"],
        [37.77, 40.71, 51.51, 50.11, 35.68, 1.35, -33.87],
        [-122.42, -74.01, -0.13, 8.68, 139.69, 103.82, 151.21],
        [420, 380, 290, 210, 260, 185, 110],
        "number",
        [390, 355, 265, 195, 230, 160, 105],
        "up",
        ["HQ", "Hub", "Hub", "Data", "Hub", "Data", "Office"],
        "Headcount"
      )
    ], "third")
  ])
])

usSection = Section("US Operations", [
  Row([
    Card("Active Customers by State (US GeoMap)", [
      GeoMap(
        "us",
        ["CA", "NY", "TX", "WA", "MA", "IL", "FL", "CO"],
        [1840, 1420, 1180, 940, 780, 690, 610, 480],
        "number",
        [1690, 1310, 1050, 860, 740, 650, 560, 440],
        "up",
        8,
        "total"
      )
    ], "half"),
    Card("US Edge POPs (US PointMap)", [
      PointMap(
        "us",
        ["San Jose", "Ashburn", "Chicago", "Dallas", "Seattle", "Miami"],
        [37.34, 39.04, 41.88, 32.78, 47.61, 25.76],
        [-121.89, -77.49, -87.63, -96.80, -122.33, -80.19],
        [980, 1240, 760, 640, 590, 420],
        "number",
        null,
        "up",
        ["West", "East", "Central", "Central", "West", "East"],
        "Gbps Peak"
      )
    ], "half")
  ])
])`,
  },
  {
    name: "5. Official Support Tickets Example",
    code: `root = Dashboard([lead, breakdown, detail])
lead = Section("", [Kpis([Kpi("Open tickets", 184, "number", 212, "down"), Kpi("Resolved this week", 96, "number", 88), Kpi("Satisfaction", 94.2, "percent", 92.8)])])
breakdown = Section("Where tickets come from", [Row([Card("Tickets by product area", [Bars(["Billing", "Login", "Reports", "Integrations", "Mobile app"], [Series("Tickets", [58, 44, 37, 29, 16], [64, 51, 30, 33, 34])], "number")], "half", "Open · this week vs last"), Card("Slowest queues", [Leaderboard(["Enterprise", "Billing", "Onboarding", "General"], [9.4, 6.1, 4.8, 2.2], {type: "number", suffix: " h"}, [8.2, 6.9, 5.5, 2.4], "down")], "half", "Median hours to first reply")])])
detail = Section("Detail", [Row([Card("Agents", [Table([Column("Agent", ["Priya", "Marco", "Aiko", "Sam"], "primary"), Column("Resolved", [31, 27, 22, 16], "number", "number"), Column("Satisfaction", [97.1, 94.8, 93.2, 90.4], "number", "percent"), Column("Status", ["On track", "On track", "On track", "Behind"], "badge", null, {"On track": "good", "Behind": "warning"})])], "full")])])`,
  },
];
