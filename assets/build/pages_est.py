"""Module 1 — Estimates & Proposals: the older front page (Estimate 2) and estimate list (Estimate 1)."""
from lib import *
import pages_client as CL

SRC = "Search clients, enquiries, estimates, brokers, organisations..."


# ---------------------------------------------------------------------------
def estimates_home():
    head = page_head("Estimates &amp; Proposals", "Create client estimates or commercial proposals. Search first to avoid duplicate records.", "file")
    client = '<section class="card tint" style="padding:20px"><div class="row top" style="gap:18px"><span class="ib soft lg" style="width:70px;height:70px">%s</span><div><h2 class="ink" style="margin:0;font-size:20px">Client Estimate</h2><p class="small">Create an estimate for a new or existing client.<br>Uses program funding and service pricing.</p>%s</div></div></section>' % (
        ic("user-solid", style="width:34px;height:34px"), btn("Create Client Estimate", ENN + "1.html", kind="primary lg", icon_r="arrow-r"))
    comm = '<section class="card orange" style="padding:20px"><div class="row top" style="gap:18px"><span class="ib soft orange lg" style="width:70px;height:70px">%s</span><div><h2 class="ink" style="margin:0;font-size:20px">Commercial Proposal</h2><p class="small" style="color:#475569">Create a proposal for a broker, organisation or supplier.<br>Define service pricing and commercial terms.</p>%s</div></div></section>' % (
        ic("building", style="width:34px;height:34px"), btn("Create Commercial Proposal", ECN + "1.html", size="lg", icon_r="arrow-r"))
    search = card("Search before you create", '<div class="row"><label class="search boxed" style="flex:1;height:40px"><input placeholder="Search by name, client ID, phone, email, NDIS/participant number..."></label>%s</div><div class="g mt" style="--cols:1fr 1fr 1fr">%s</div>' % (
        btn("Search", None, kind="primary lg"), "".join('<div class="card"><div class="card-b row top">%s<div><b>%s</b><div class="muted small">%s</div></div></div></div>' % (
            '<input type="checkbox" checked style="width:18px;height:18px;accent-color:var(--primary)">', t, s) for t, s in [
            ("Clients", "Client master records"), ("Enquiries", "Open and closed enquiries"), ("Estimates", "Existing client estimates")])),
        icon="search", sub="Search across clients, enquiries and existing estimates to avoid duplicates.", acts=btn("Search tips", None, icon="info", size="sm"))
    ql = card("Quick links", '<div class="g" style="--cols:repeat(4,1fr)">%s</div>' % "".join(
        '<a class="card" href="%s"><div class="card-b row top">%s<div style="flex:1"><b class="small">%s</b><div class="muted xs">%s</div></div>%s</div></a>' % (
            L(t), ib(i, "soft " + c, "lg"), ti, s, ic("arrow-r", "blue")) for i, c, ti, s, t in [
            ("user", "green", "New Client Estimate", "Search first, then create new client estimate.", ENN + "1.html"),
            ("pencil", "red", "Continue Draft", "View and continue draft estimates.", EST_LIST),
            ("clock", "", "Recent Estimates", "View latest estimates you have worked on.", EST_LIST),
            ("file", "purple", "Estimate Templates", "Use saved service templates to speed up entry.", None)]),
        icon="bolt", sub="Common tasks to get started.")
    rows = [("EST-000125", "Mary Smith", "Support at Home", "1 Jul – 30 Sep 2026", "Draft", "$3,245.60", "25/09/2026"),
            ("EST-000124", "Ahmed Khan", "NDIS", "1 Jul – 30 Sep 2026", "Pending Review", "$4,120.00", "24/09/2026"),
            ("EST-000123", "Li Mei", "Support at Home", "1 Oct – 31 Dec 2026", "Approved", "$2,860.50", "22/09/2026"),
            ("EST-000122", "David Lee", "Private", "1 Jul – 30 Sep 2026", "Draft", "$1,980.00", "21/09/2026"),
            ("EST-000121", "Sarah Jones", "NDIS", "1 Jul – 30 Sep 2026", "Draft", "$5,240.00", "19/09/2026")]
    recent = card("Recent Estimates", table(["Estimate ID", "Client", "Program", "Period", "Status", "Total (Ex. GST)", "Updated", ""], [
        [a(r[0], ENE + "3.html", "lnk"), r[1], r[2], r[3], status(r[4], ""), r[5], r[6], ic("more-v", "blue")] for r in rows], hrefs=[ENE + "3.html"] * 5),
        icon="file", acts=a("View all", EST_LIST, "lnk"), bcls="flush")
    tasks = card("My Tasks", "".join('<div class="row top" style="padding:9px 0;border-bottom:1px solid var(--line-soft)">%s<div style="flex:1"><b class="small">%s</b><div class="muted small">%s</div></div><span class="muted small">%s</span></div>' % (
        ib(i, "soft " + c), t, s, d) for i, c, t, s, d in [
        ("check", "red", "Complete estimate for Mary Smith", "Draft • EST-000125", "25 Sep"), ("check", "yellow", "Client follow up – Ahmed Khan", "Pending Review • EST-000124", "24 Sep"),
        ("check", "green", "Review estimate for Li Mei", '<span class="green">Approved</span> • EST-000123', "22 Sep"), ("check", "", "Update services – David Lee", "Draft • EST-000122", "21 Sep"),
        ("check", "", "Send estimate to client – Sarah Jones", "Draft • EST-000121", "19 Sep")]), icon="list-check", acts=a("View all", EST_LIST, "lnk small"))
    summ = card("Estimate Summary <small>(This Quarter)</small>", '<div class="row" style="gap:18px">%s%s</div>' % (
        donut([(14, "#0b5cff"), (6, "#facc15"), (5, "#16a34a"), (3, "#94a3b8")], "28", "Estimates", 130, 7),
        legend([("#0b5cff", "Draft", "14 &nbsp; 50%"), ("#facc15", "Pending Review", "6 &nbsp; 21%"), ("#16a34a", "Approved", "5 &nbsp; 18%"), ("#94a3b8", "Declined / Other", "3 &nbsp; 11%")])),
        icon="bars")
    byp = card("Estimates by Program", hbars([("Support at Home", 12, "#5b8def", "<b>12</b>"), ("NDIS", 8, "#5b8def", "<b>8</b>"), ("Private", 5, "#5b8def", "<b>5</b>"), ("Other", 3, "#5b8def", "<b>3</b>")], 12, 200, "110px"),
               icon="bars", acts='<span class="small">This Quarter</span>')
    content = head + g("minmax(0,1fr) 400px", stack(g("1fr 1fr", client, comm), search, ql, recent), stack(tasks, summ, byp))
    return shell("Estimates & Proposals", content, "", "est", "SD", SRC, side=CL.sidebar_v("est2", "Estimates & Proposals"), cls="e2z")


def line_chart():
    pts1 = [(0, 3), (1, 6), (2, 8.5), (3, 9.2), (4, 10), (5, 13)]
    pts2 = [(0, 1.8), (1, 3.4), (2, 4.6), (3, 5.6), (4, 6.6), (5, 8.5)]

    def poly(pts, color):
        coords = " ".join("%d,%d" % (40 + x * 64, 130 - y * 8) for x, y in pts)
        dots = "".join('<circle cx="%d" cy="%d" r="3.5" fill="%s"/>' % (40 + x * 64, 130 - y * 8, color) for x, y in pts)
        return '<polyline points="%s" fill="none" stroke="%s" stroke-width="2.5"/>%s' % (coords, color, dots)
    grid = "".join('<line x1="30" x2="370" y1="%d" y2="%d" stroke="#e5e9f2"/><text x="10" y="%d" font-size="10" fill="#64748b">%d</text>' % (130 - v * 8, 130 - v * 8, 134 - v * 8, v) for v in (0, 5, 10, 15))
    labels = "".join('<text x="%d" y="148" font-size="10" fill="#475569" text-anchor="middle">%s</text>' % (40 + i * 64, m) for i, m in enumerate(["Apr", "May", "Jun", "Jul", "Aug", "Sep"]))
    return '<svg viewBox="0 0 380 155" width="100%%">%s%s%s%s</svg>' % (grid, poly(pts2, "#93b4f5"), poly(pts1, "#0b5cff"), labels)


def estimates_list():
    head = page_head("Estimates", "Create, track and manage estimates from the Calculator.", "clipboard",
                     btn("Create New Estimate", EST_HOME, kind="primary lg", icon="plus"), round_icon=True)
    st = stats([("file", "blue", "Draft / Generated", "12", "Not yet sent"), ("send", "orange", "Sent", "18", "Awaiting response"),
                ("check", "green", "Accepted", "5", "Client wants to proceed"), ("dollar", "purple", "Total Estimated Value", "$48,620", "Of open estimates")])
    by_status = card("Estimates by Status", '<div class="row" style="gap:20px">%s%s</div>' % (
        donut([(12, "#0b5cff"), (18, "#fb923c"), (5, "#facc15"), (3, "#16a34a")], "38", "Estimates", 160, 9),
        legend([("#0b5cff", "Draft", "12 (32%)"), ("#fb923c", "Sent", "18 (47%)"), ("#facc15", "Follow-up", "5 (13%)"), ("#16a34a", "Accepted", "3 (8%)")])), hcls="plain")
    vbars = '<div class="vbars" style="--h:150px">%s</div><div class="vlabels">%s</div>' % (
        "".join('<div><b>%s</b><i style="height:%d%%;background:%s"></i></div>' % (v, h, c) for v, h, c in [
            ("$22,450", 75, "#3b82f6"), ("$15,680", 52, "#a78bfa"), ("$7,920", 26, "#34d399"), ("$2,570", 9, "#fb923c")]),
        "".join("<span>%s</span>" % l_ for l_ in ["Aged Care", "NDIS", "Private", "Other"]))
    by_prog = card("Estimated Value by Program", vbars, hcls="plain")
    trend = card("Estimates Trend (Last 6 Months)", line_chart(), hcls="plain", acts='<span class="row small"><span class="dot" style="background:#0b5cff"></span>Created <span class="dot" style="background:#93b4f5"></span>Sent</span>')
    tb = tabs([("All (38)", "", EST_LIST), ("Draft (12)", "", None), ("Sent (18)", "", None), ("Follow-up (5)", "", None), ("Accepted (5)", "", None),
               ("Converted (3)", "", None), ("Expired / Closed (6)", "", None)], "All (38)", "boxed")
    filt = '<div class="row wrap" style="padding:10px 0">%s%s%s%s%s%s%s%s</div>' % (
        '<label class="search boxed" style="width:210px"><input placeholder="Search by name, estimate ID..."></label>',
        fld("Program", sel_("All", w="125px")), fld("Person Type", sel_("All", w="125px")), fld("Status", sel_("All", w="115px")), fld("Assigned To", sel_("All", w="115px")),
        inp("", "Start date  →  End date", icon="calendar", w="200px"), btn("More Filters", None, icon="filter"), btn("Clear", None, icon="refresh", kind="ghost"))
    rows = [("EST-000245", "Mary Smith", MARY_ENQ, "Enquiry", "Aged Care", "3 services", "$4,320.00", "$864.00", "$3,456.00", "Sent", "15/10/2026", "Sarah Lee", '<span class="blue">Follow up<br>23/09/2026</span>'),
            ("EST-000244", "Ahmed Ali", "CL-000567", "Client", "Aged Care", "2 services", "$1,980.00", "$396.00", "$1,584.00", "Generated", "30/10/2026", "John Tan", "Send to client"),
            ("EST-000243", "Linda Nguyen", "ENQ-2026-0050", "Enquiry", "NDIS", "4 services", "$6,120.00", "$1,224.00", "$4,896.00", "Draft", "-", "Emily Tran", "Complete estimate"),
            ("EST-000242", "Robert Chen", "CL-000489", "Client", "Aged Care", "1 service", "$850.00", "$170.00", "$680.00", "Follow-up", "10/10/2026", "Sarah Lee", '<span class="blue">Call client<br>22/09/2026</span>'),
            ("EST-000241", "Priya Sharma", "ENQ-2026-0049", "Enquiry", "Aged Care", "5 services", "$8,450.00", "$1,690.00", "$6,760.00", "Accepted", "01/10/2026", "Michael Kim", a("Convert to client", ENC + "7.1.html", "lnk"))]
    tbl = table(["Estimate ID", "Person Name<br><small style=\"font-weight:400\">Client ID / Enquiry ID</small>", "Person Type", "Program", "Services", "Total Cost", "Client<br>Contribution",
                 "Funding Portion", "Status", "Valid Until", "Assigned To", "Next Action", "Actions"], [
        [a(r[0], ENE + "3.html", "lnk b"), "%s<small>%s</small>" % (r[1], r[2]), pill(r[3], "orange" if r[3] == "Enquiry" else "blue"), r[4], r[5], r[6], r[7], r[8],
         status(r[9], ""), r[10], r[11], r[12], ic("more", "blue")] for r in rows], hrefs=[ENE + "3.html"] * 5, check=True)
    content = head + st + g("1fr 1.1fr 1.1fr", by_status, by_prog, trend) + '<div class="mt"></div>' + tb + card(None, filt + tbl + pager("Showing 1–5 of 38 estimates", ("1", "2", "3", "4", "5"), rows_per="5"), bcls="")
    return shell("Estimates", content, "", "est", "SD", "Search clients, enquiries, estimates, services...",
                 side=CL.sidebar_v("est1", "Estimates"))
