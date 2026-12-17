"""Enquiries home, New Enquiry, Module 2 (Relationships & Agreements) and the prototype map."""
import json

from lib import *
import pages_client as CL
import pages_enq2 as E2
import pages_est2 as ES2

SRC = "Search clients, enquiries, services, documents..."

# ---------------------------------------------------------------------------
def enquiries_home():
    rows = [
        ["ENQ-2026-0048", "23 Sep 2026", "Jordan Lee", "Individual", "New Client / Services", "Support at Home", "Website", "New", "Initial call", "Unassigned", E2.EC["6"]],
        ["ENQ-2026-0047", "22 Sep 2026", "Helping Hands Pty Ltd", "Supplier", "Provider Partnership", "NDIS / SAH", "Event", "In Progress", "Follow up", "Lisa Wong", E2.NS["7"]],
        ["ENQ-2026-0046", "22 Sep 2026", "Mary Smith", "Existing Client", "Additional Services", "Support at Home", "Phone", "In Progress", "Prepare estimate", "Sarah Chen", ES2.X["W"]],
        ["ENQ-2026-0045", "21 Sep 2026", "David Nguyen", "Individual", "Transport Support", "NDIS", "Referral", "Estimate Created", "Send estimate", "Michael Tan", E2.NCL["12"]],
        ["ENQ-2026-0044", "21 Sep 2026", "CareConnect Agency", "Broker", "Referral Partnership", "SAH", "Referral", "Working", "Call broker", "Emily Davis", None],
        ["ENQ-2026-0043", "20 Sep 2026", "Amira Ali", "Individual", "Home Modifications", "Support at Home", "Google Ads", "Contacted", "Book appointment", "Sarah Chen", E2.NCL["11"]],
        ["ENQ-2026-0042", "19 Sep 2026", "Ben Carter", "Individual", "General Enquiry", "Not specified", "Website", "New", "Initial email", "Unassigned", E2.NCL["7"]],
        ["ENQ-2026-0041", "19 Sep 2026", "SilverCare Supplies", "Supplier", "Product Enquiry", "N/A", "Phone", "Working", "Send info pack", "Emily Davis", E2.ES["7"]],
        ["ENQ-2026-0040", "18 Sep 2026", "Lisa Wong", "Existing Client", "Plan Review", "Support at Home", "Phone", "Estimate Created", "Follow up", "John Smith", E2.EC["11"]],
        ["ENQ-2026-0039", "18 Sep 2026", "Community Health", "Broker", "Referral Partnership", "NDIS", "Event", "Not Proceeding", "Close enquiry", "Sarah Chen", None],
    ]
    for r in rows:
        r[10] = L(r[10])
    actions = btn("Import", None, icon="upload", size="lg") + btn("Export", None, icon="download", size="lg") + split_btn("New Enquiry", NEWENQ, [
        ("user", "Client enquiry", E2.EC["1"]), ("building", "Supplier enquiry", E2.ES["1"])], kind="primary", size="lg", icon="plus")
    head = page_head('Enquiries <span class="info-dot">i</span>', "Manage enquiries from new and existing clients, suppliers, brokers and other sources.", "enquiry", actions)
    st = stats([("enquiry", "blue", "Total Enquiries", '128 <span class="pill green">↑ 12%</span>', "All enquiries"), ("file", "orange", "New", "24", "Not yet contacted"),
                ("users-solid", "purple", "In Progress", "58", "Contacted / Working"), ("file-dollar", "purple", "Estimates Created", "28", "Awaiting response"),
                ("check-circle", "green", "Converted", "32", "Became clients / partners"), ("x-circle", "red", "Not Proceeding", "14", "Closed enquiries")])
    tabs_html = ('<nav class="tabs" id="etabs" style="margin:0;padding:0 8px">%s<span class="sp"></span><a href="#" class="blue small">%s My Enquiries</a></nav>' % ("".join(
        '<a href="#" class="%s" data-filter="%s">%s</a>' % ("on" if f == "all" else "", f, l_) for f, l_ in [
            ("all", "All Enquiries (128)"), ("new", "New (24)"), ("progress", "In Progress (58)"), ("estimate", "Estimates (28)"),
            ("converted", "Converted (32)"), ("notproceeding", "Not Proceeding (14)")]), ic("star")))
    filt = '<div class="row wrap" style="padding:10px 12px;align-items:flex-end">%s%s%s</div>' % (
        '<label class="search boxed" style="width:200px">%s<input placeholder="Search by name, phone, email, enquiry ID..."></label>' % ic("search"),
        "".join(fld(l_, sel_(v, w="88px")) for l_, v in [("Person Type", "All"), ("Enquiry Reason", "All"), ("Program", "All"), ("Source", "All"),
                                                         ("Status", "All"), ("Assigned Team", "All"), ("Date Range", "Last 3 mo.")]),
        btn("More Filters", None, icon="filter", size="sm"))
    table_html = ('<div class="tbl-wrap"><table class="tbl compact nowrap" style="font-size:11px"><thead><tr><th><input type="checkbox"></th><th>Enquiry ID</th><th>Date</th><th>Person / Organisation</th><th>Type</th>'
                  '<th>Enquiry Reason</th><th>Program Interest</th><th>Source</th><th>Status</th><th>Next Action</th><th>Assigned To</th><th>Actions</th></tr></thead><tbody id="rows"></tbody></table></div>')
    listing = card(None, tabs_html + filt + table_html + pager("Showing 1–10 of 128 enquiries", ("1", "2", "3", "4", "5", "…", "13"), rows_per="10"), bcls="flush")
    charts = g("1fr 1fr 1fr 1fr",
               card("Enquiries by Source", '<div class="row">%s%s</div>' % (
                   donut([(45, "#3b82f6"), (28, "#8b5cf6"), (18, "#f97316"), (17, "#22c55e"), (12, "#facc15"), (8, "#fb923c")], "128", "Total", 110, 6),
                   legend([("#3b82f6", "Website", "45 (35%)"), ("#8b5cf6", "Referral", "28 (22%)"), ("#f97316", "Event", "18 (14%)"), ("#22c55e", "Phone", "17 (13%)"),
                           ("#facc15", "Google Ads", "12 (9%)"), ("#fb923c", "Other", "8 (6%)")])), hcls="plain"),
               card("Enquiries by Reason", hbars([("New Client / Services", 42, "#3b82f6", "42"), ("Additional Services", 24, "#a78bfa", "24"), ("Provider Partnership", 18, "#8b5cf6", "18"),
                                                ("General Enquiry", 16, "#f97355", "16"), ("Plan Review", 14, "#facc15", "14"), ("Other", 14, "#6366f1", "14")], 42, 110, "130px"), hcls="plain"),
               card("Conversion Funnel", hbars([("New", 100, "#8fc0ec", "24 (100%)"), ("Contacted", 80, "#8fc0ec", "58 (80%)"), ("Estimate Created", 49, "#8fc0ec", "28 (49%)"),
                                                ("Awaiting Response", 31, "#8fc0ec", "18 (31%)"), ("Converted", 25, "#8fc0ec", "32 (25%)")], 100, 70, "110px"), hcls="plain"),
               card("Enquiries by Program Interest", hbars([("Support at Home", 48, "#3b82f6", "48"), ("NDIS", 32, "#e879f9", "32"), ("Home Modifications", 18, "#4ade80", "18"),
                                                            ("Allied Health", 12, "#a5b4fc", "12"), ("Other", 18, "#6366f1", "18")], 48, 100, "120px"), hcls="plain"))
    details = card("Enquiry Details", (
        '<div class="row" style="gap:14px">%s<div><b id="d-name" style="font-size:16px">Jordan Lee</b><div class="row small mt-s"><span class="pill gray" id="d-id">ENQ-2026-0048</span><span id="d-status"></span></div></div></div>'
        '<ul class="chk plain mt" style="font-size:12px"><li><span class="blue">%s</span><div>0412 345 678</div></li><li><span class="blue">%s</span><div>jordan.lee@email.com</div></li><li><span class="blue">%s</span><div>Sydney NSW 2000</div></li></ul>'
        '<a id="d-open" class="btn primary block mt-s" href="%s">Open Enquiry</a>'
        '<dl class="kv mt" style="--k:100px"><dt>Person Type</dt><dd id="d-ptype"></dd><dt>Enquiry Reason</dt><dd id="d-etype"></dd><dt>Program Interest</dt><dd id="d-program"></dd>'
        '<dt>Source</dt><dd id="d-source"></dd><dt>Created</dt><dd>23 Sep 2026 10:15am</dd><dt>Assigned To</dt><dd id="d-assigned"></dd><dt>Next Action</dt><dd id="d-next"></dd></dl>'
        '<div class="row between mt"><b class="ink">Recent Activity</b><a class="lnk small" href="%s">View all</a></div>'
        '<ul class="tl mt-s"><li>%s<div><b>Enquiry created</b><small>23 Sep 2026, 10:15am</small><small>Website form submission</small></div></li>'
        '<li>%s<div><b>Auto-check for existing clients</b><small>23 Sep 2026, 10:15am</small><small>No exact match found</small></div></li>'
        '<li>%s<div><b>Added to intake queue</b><small>23 Sep 2026, 10:16am</small></div></li></ul>'
        '<div class="row between mt"><b class="ink">Quick Actions</b></div><div class="g tight mt-s" style="--cols:1fr 1fr">%s</div>') % (
        '<span class="av slate" id="d-initials" style="width:46px;height:46px;font-size:16px">JL</span>',
        ic("phone"), ic("mail"), ic("pin"), L(E2.EC["6"]), L(E2.EC["14"]), ib("plus"), ib("check", "green"), ib("check", "green"),
        "".join(btn(l_, t, icon=i, size="sm") for i, l_, t in [("chat", "Log Interaction", E2.EC["8.1"]), ("calendar", "Book Appointment", E2.EC["10"]),
                                                               ("calc", "Open Calculator", CALC), ("edit", "Create Task", None)]) +
        '<div style="grid-column:span 2">%s</div>' % menu_btn("More Actions", [("user-plus", "Assign", None), ("check-circle", "Convert to client", E2.NCL["7.1"])], size="sm")),
        acts=ic("x"))
    script = """<script>
(function () {
  var TYPES = {"Individual": ["user-solid", "#1d4ed8"], "Supplier": ["users-solid", "#7c3aed"], "Existing Client": ["user-solid", "#f97316"], "Broker": ["broker", "#ef4444"]};
  var STATUS = {"New": ["blue", "new"], "In Progress": ["purple", "progress"], "Estimate Created": ["orange", "estimate"], "Working": ["yellow", "progress"],
                "Contacted": ["pink", "progress"], "Not Proceeding": ["red", "notproceeding"]};
  var rows = %s;
  var icon = function (id) { return '<svg class="i"><use href="#i-' + id + '"/></svg>'; };
  var pill = function (s) { return '<span class="pill ' + STATUS[s][0] + '">' + s + '</span>'; };
  var tbody = document.getElementById("rows"), selected = rows[0][0];
  function render(filter) {
    tbody.innerHTML = rows.filter(function (r) { return filter === "all" || STATUS[r[7]][1] === filter; }).map(function (r) {
      var t = TYPES[r[3]];
      return '<tr data-id="' + r[0] + '"><td><input type="checkbox"></td><td>' + r[0] + '</td><td>' + r[1] + '</td><td><a class="lnk" href="' + r[10] + '">' + r[2] + '</a></td>' +
        '<td><span class="row" style="gap:5px"><span style="color:' + t[1] + '">' + icon(t[0]) + '</span>' + r[3] + '</span></td><td>' + r[4] + '</td><td>' + r[5] + '</td><td>' + r[6] + '</td>' +
        '<td>' + pill(r[7]) + '</td><td>' + r[8] + '</td><td>' + r[9] + '</td><td><span class="row blue" style="gap:12px">' + icon("phone") + icon("calendar") + '<a href="' + r[10] + '">' + icon("more") + '</a></span></td></tr>';
    }).join("") || '<tr><td colspan="12" class="center muted" style="padding:24px">No enquiries in this view.</td></tr>';
    select(selected);
  }
  function select(id) {
    selected = id;
    tbody.querySelectorAll("tr").forEach(function (tr) { tr.classList.toggle("sel", tr.dataset.id === id); });
    var r = rows.filter(function (x) { return x[0] === id; })[0];
    if (!r) return;
    var set = function (k, v) { document.getElementById(k).innerHTML = v; };
    set("d-initials", r[2].split(/\\s+/).map(function (w) { return w[0]; }).slice(0, 2).join("").toUpperCase());
    set("d-name", r[2]); set("d-id", r[0]); set("d-status", pill(r[7])); set("d-ptype", r[3]); set("d-etype", r[4]);
    set("d-program", r[5]); set("d-source", r[0] === "ENQ-2026-0048" ? "Website (Calculator)" : r[6]); set("d-assigned", r[9]); set("d-next", r[8]);
    document.getElementById("d-open").setAttribute("href", r[10]);
  }
  tbody.addEventListener("click", function (e) {
    var tr = e.target.closest("tr[data-id]");
    if (tr && !e.target.closest("a, input")) select(tr.dataset.id);
  });
  document.getElementById("etabs").addEventListener("click", function (e) {
    var t = e.target.closest("[data-filter]");
    if (!t) return;
    e.preventDefault(); e.stopPropagation();
    document.querySelectorAll("#etabs [data-filter]").forEach(function (x) { x.classList.toggle("on", x === t); });
    render(t.dataset.filter);
  }, true);
  render("all");
})();
</script>""" % json.dumps(rows)
    content = head + st + g("minmax(0,1fr) 270px", stack(listing, charts), details)
    body = CL.sidebar_v("v2home", "Enquiries") + '<main class="main">' + E2.topbar2("SC", "Search enquiries, people, organisations, phone, email, source...") + \
        '<div class="content dense ats hmz">' + content + "</div></main>"
    return document("Enquiries", body, "", "shell", extra_js=script)


# ---------------------------------------------------------------------------
# Module 2 — Relationships & Agreements
# ---------------------------------------------------------------------------
M2_SRC = "Search clients, organisations, suppliers, agreements..."


def type_pill(t):
    return pill(t, "blue" if t == "Commercial" else "pink")


def view_btn(target=None):
    return menu_btn("View", [("eye", "View", target), ("pencil", "Edit", target), ("download", "Download", None)], size="xs")


def m2_dash():
    actions = '<div class="row" style="gap:0">%s</div>%s' % (menu_btn("New Agreement", [("building", "Commercial agreement", M2_CA), ("user", "Client service agreement", CSA),
                                                                                     ("file", "From accepted proposal", ES2.CE["F"])], kind="primary lg", icon="plus"), btn("", None, icon="more-v", size="lg"))
    head = page_head("Relationships &amp; Agreements", "Manage commercial agreements with brokers and suppliers, and client service agreements.", "file", actions, round_icon=True)
    tb = tabs([("Overview", "", M2_DASH), ("Commercial Agreements", "", M2_CA), ("Client Service Agreements", "", CSA)], "Overview")
    st = stats([("file", "blue", "Total Agreements", "102", "56 commercial · 46 client service"), ("briefcase", "green", "Active Commercial", "56", "55% of total"),
                ("users", "purple", "Active Client Service", "30", "29% of total"), ("clock", "blue", "Pending Approval", "9", "Awaiting review"),
                ("calendar", "orange", "Expiring in 30 Days", "7", "Within 30 days"), ("alert", "red", "Compliance Issues", "5", "Missing documents")])
    filt = card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s%s%s</div>' % (
        '<label class="search boxed" style="flex:1">%s<input placeholder="Search agreements by name, broker, supplier, client, ABN..."></label>' % ic("search"),
        fld("Status", sel_("All Statuses", w="160px")), fld("Party Type", sel_("All Parties", w="160px")), fld("Program", sel_("All Programs", w="150px")),
        fld("Expiry Date", inp("All Dates", icon="calendar", w="170px")), btn("More Filters", None, icon="filter")))
    recent_rows = [("CA-2026-001", "ABC Brokerage Agreement", "Commercial", "ABC Brokerage Pty Ltd", "Active", "01/07/2026", "30/06/2028"),
                   ("SA-2026-015", "Mary Smith Service Agreement", "Client Service", "Mary Smith", "Active", "01/09/2026", "31/08/2027"),
                   ("CA-2026-002", "MoveWell Physio Agreement", "Commercial", "Move Well Physio", "Active", "01/09/2026", "31/08/2028"),
                   ("SA-2026-017", "James Thompson Agreement", "Client Service", "James Thompson", "Pending", "01/10/2026", "30/09/2027"),
                   ("CA-2026-003", "Bright Health Pty Ltd", "Commercial", "Bright Health Pty Ltd", "Draft", "-", "-"),
                   ("CA-2026-004", "CareSupplies Co Agreement", "Commercial", "CareSupplies Co", "Active", "15/11/2026", "14/11/2027"),
                   ("SA-2026-018", "Robert Chan Service Agreement", "Client Service", "Robert Chan", "Active", "01/12/2026", "30/11/2027"),
                   ("CA-2026-005", "Allied Health Network", "Commercial", "Allied Health Network", "Active", "01/01/2026", "31/12/2027")]

    def tgt(no):
        return M2_PS if no == "CA-2026-001" else (M2_CA if no.startswith("CA") else None)
    recent = card("Recent Agreements", table(["Agreement No.", "Agreement Name", "Type", "Party / Client", "Status", "Start Date", "End Date", "Actions"], [
        [a(r[0], tgt(r[0]), "lnk"), r[1], type_pill(r[2]), r[3], status(r[4], ""), r[5], r[6], view_btn(tgt(r[0]))] for r in recent_rows], "compact",
        hrefs=[tgt(r[0]) for r in recent_rows]), icon="file", acts=a("View All", M2_CA, "lnk small"), bcls="flush")
    pending = card("Pending Approval / Review", table(["Agreement No.", "Agreement Name", "Type", "Party / Client", "Submitted", "Days", "Actions"], [
        [a(n, None, "lnk"), nm, type_pill(t), p, s, pill(d, "orange"), view_btn()] for n, nm, t, p, s, d in [
            ("SA-2026-017", "James Thompson", "Client Service", "James Thompson", "01/10/2026", "1"), ("CA-2026-006", "Regional Brokers", "Commercial", "Regional Brokers", "29/09/2026", "3"),
            ("SA-2026-020", "Linda Nguyen", "Client Service", "Linda Nguyen", "28/09/2026", "4"), ("CA-2026-007", "Health Equip Co", "Commercial", "Health Equip Co", "26/09/2026", "6"),
            ("SA-2026-021", "Peter Walsh", "Client Service", "Peter Walsh", "25/09/2026", "7")]], "compact"), icon="clock", acts=a("View All", None, "lnk small"), bcls="flush")
    by_type = card("Agreements by Type", '<div class="row" style="gap:20px">%s%s</div>' % (donut([(56, "#3b5bfd"), (46, "#9b59f6")], "102", "Total", 130, 7),
                                                                                         legend([("#3b5bfd", "Commercial Agreements", "56 (55%)"), ("#9b59f6", "Client Service Agreements", "46 (45%)")])), icon="file")
    by_status = card("Agreement Status", '<div class="row" style="gap:20px">%s%s</div>' % (donut([(86, "#16a34a"), (6, "#f59e0b"), (5, "#3b82f6"), (5, "#ef4444")], "102", "Total", 130, 7),
                                                                                           legend([("#16a34a", "Active", "<b>86 (84%)</b>"), ("#f59e0b", "Pending", "<b>6 (6%)</b>"), ("#3b82f6", "Draft", "<b>5 (5%)</b>"), ("#ef4444", "Expired", "<b>5 (5%)</b>")])), icon="clock")
    expiry = card("Agreements Approaching Expiry", table(["Agreement No.", "Agreement Name", "Type", "Party / Client", "End Date", "Days Left", "Actions"], [
        [a(n, M2_CA if n.startswith("CA") else None, "lnk"), nm, type_pill(t), p, e, pill(d, "orange"), view_btn()] for n, nm, t, p, e, d in [
            ("CA-2024-010", "CareSupplies Co", "Commercial", "CareSupplies Co", "30/06/2026", "28"), ("SA-2024-015", "City Pharmacy", "Client Service", "City Pharmacy", "31/10/2026", "121"),
            ("CA-2024-011", "Home Care Supplies", "Commercial", "Home Care Supplies", "15/11/2026", "136"), ("CA-2025-004", "Allied Health Network", "Commercial", "Allied Health Network", "30/06/2027", "259"),
            ("CA-2025-006", "Robert Chan Services", "Commercial", "Robert Chan Services", "30/11/2027", "412")]], "compact"),
        icon="clock", color="red", acts=a("View All", M2_CA, "lnk small"), bcls="flush")
    parties = card("Top Agreement Parties", table(["Organisation / Party", "Type", "Active Agreements", "Total", "Actions"], [
        [a(n, None, "lnk"), pill(t, "blue" if t == "Supplier" else "orange"), "<b class=\"green\">%s</b>" % ac, tot, view_btn(M2_PS if n.startswith("ABC") else None)] for n, t, ac, tot in [
            ("CareSupplies Co", "Supplier", "8", "9"), ("Allied Health Network", "Supplier", "6", "7"), ("ABC Brokerage Pty Ltd", "Broker", "6", "6"),
            ("Move Well Physio", "Supplier", "5", "6"), ("City Pharmacy", "Supplier", "4", "5")]], "compact"), icon="users", acts=a("View All", None, "lnk small"), bcls="flush")
    act = card("Recent Activity", "".join('<div class="row top" style="padding:6px 0;border-bottom:1px solid var(--line-soft)">%s<div style="flex:1" class="small">%s<div class="muted xs">%s</div></div><span class="muted xs">%s</span></div>' % (
        av(i, "sm"), t, s, w) for i, t, s, w in [
        ("SD", '<b>Song Doan</b> approved <a class="lnk" href="%s">CA-2026-001</a>' % L(M2_PS), "ABC Brokerage Agreement", "2 hours ago"),
        ("KL", '<b>Karen Lee</b> submitted <span class="blue">SA-2026-017</span> for review', "James Thompson Service Agreement", "4 hours ago"),
        ("MJ", '<b>Michael Jones</b> uploaded document', "MoveWell Physio Agreement", "6 hours ago"),
        ("RT", 'Agreement <span class="blue">SA-2026-015</span> activated', "Mary Smith Service Agreement", "1 day ago"),
        ("RT", '<b>Rachel Tan</b> requested renewal', "CA-2024-010 CareSupplies Co", "2 days ago")]), icon="history", acts=a("View All", None, "lnk small"))
    comp = card("Compliance &amp; Missing Documents", table(["Agreement No.", "Issue", "Party / Client", "Days", "Actions"], [
        [a(n, None, "lnk"), '<span class="red">%s</span>' % i, p, pill(d, "red"), view_btn()] for n, i, p, d in [
            ("CA-2025-008", "Missing Insurance Cert", "Health Equip Co", "12"), ("SA-2025-012", "Missing WWCC", "Peter Walsh", "8"),
            ("CA-2025-011", "Missing Financials", "Regional Brokers", "6"), ("SA-2025-016", "Missing Care Plan", "Linda Nguyen", "4"),
            ("CA-2025-009", "Expired Insurance", "City Pharmacy", "2")]], "compact"), icon="alert", color="red", acts=a("View All", None, "lnk small"), bcls="flush")
    content = head + tb + st + filt + '<div class="mt"></div>' + g("1.25fr 1fr", stack(recent, g("1fr 1fr", by_type, by_status)), stack(pending, expiry)) + \
        '<div class="mt"></div>' + g("1fr 1fr 1fr", parties, act, comp)
    return shell("Relationships & Agreements", content, "", "rel", "SD", M2_SRC, side=CL.sidebar_v("m2", "Relationships & Agreements"), cls="dense ats m2z", burger=True)


def m2_commercial():
    actions = menu_btn("New Commercial Agreement", [("file", "Blank agreement", None), ("file-dollar", "From accepted proposal", ES2.CE["F"])], kind="primary lg", icon="plus") + btn("", None, icon="more-v", size="lg")
    head = crumbs([("Relationships &amp; Agreements", M2_DASH), ("Commercial Agreements", None)]) + page_head(
        "Commercial Agreements", "Manage agreements with brokers, intermediaries, organisations and suppliers, including pricing schedules and linked clients.", "file", actions, round_icon=True)
    tb = tabs([("Agreement Register", "", M2_CA), ("Pricing Schedules", "", M2_PS), ("Linked Clients", "", AG_LINK), ("Client Overrides", "", AG_OVR),
               ("Compliance &amp; Documents", "", AG_COMP), ("Renewals &amp; Versions", "", AG_REN), ("Activity History", "", AG_ACT)], "Agreement Register")
    st = stats([("file", "blue", "Total Agreements", "56", "32 brokers · 24 suppliers"), ("check", "green", "Active Agreements", "42", "75% of total"),
                ("clock", "purple", "Pending / Draft", "8", "Awaiting approval"), ("alert", "red", "Expiring Soon", "6", "Within 90 days")])
    filt = card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s%s%s</div>' % (
        '<label class="search boxed" style="flex:1">%s<input placeholder="Search by agreement no., name, broker, supplier, organisation, ABN, client or contact..."></label>' % ic("search"),
        fld("Relationship Type", sel_("All Types", w="150px")), fld("Status", sel_("All Statuses", w="150px")), fld("Program", sel_("All Programs", w="150px")),
        fld("Effective Date", sel_("All Dates", w="150px")), btn("More Filters", None, icon="filter")))
    quick = '<div class="row mt">%s%s</div>' % ('<span class="small">Quick Filters:</span>', chips([(None, "All Agreements", "56"), (None, "Active", "42"), (None, "Pending", "8"),
                                                                                                   (None, "Draft", "4"), (None, "Expiring (90 days)", "6"), (None, "Expired", "4")], "All Agreements"))
    rows = [("CA-2026-001", "ABC Brokerage Agreement", "ABC Brokerage Pty Ltd", "Broker", "SAH, HCP, NDIS", "01/07/2026", "30/06/2028", "Active", "100", "2", "14/10/2026"),
            ("CA-2026-002", "Move Well Physio Agreement", "Move Well Physio", "Supplier", "SAH, HCP", "01/09/2026", "31/08/2028", "Active", "45", "1", "12/10/2026"),
            ("CA-2025-004", "Allied Health Network", "Allied Health Network", "Supplier", "NDIS", "01/07/2025", "30/06/2027", "Active", "32", "2", "10/10/2026"),
            ("CA-2025-007", "Go Transport Agreement", "Go Transport", "Supplier", "SAH, NDIS", "15/08/2025", "14/08/2027", "Active", "28", "1", "08/10/2026"),
            ("CA-2024-010", "Care Supplies Agreement", "CareSupplies Co", "Supplier", "SAH", "01/01/2025", "30/06/2026", "Expiring", "25", "1", "07/10/2026"),
            ("CA-2026-003", "Bright Health Pty Ltd Agreement", "Bright Health Pty Ltd", "Supplier", "SAH, HCP", "01/10/2026", "30/09/2028", "Pending", "0", "1", "05/10/2026"),
            ("CA-2024-011", "Home Care Supplies Agreement", "Home Care Supplies", "Supplier", "HCP", "15/11/2024", "15/11/2026", "Expired", "12", "1", "30/09/2026"),
            ("CA-2024-015", "City Pharmacy Agreement", "City Pharmacy", "Supplier", "HCP, NDIS", "01/11/2024", "31/10/2026", "Expired", "8", "1", "28/09/2026"),
            ("CA-2025-006", "Robert Chan Services", "Robert Chan", "Supplier", "NDIS", "01/12/2025", "30/11/2027", "Active", "18", "1", "25/09/2026"),
            ("CA-2026-017", "Quality Care Services", "Quality Care Services", "Supplier", "SAH", "01/11/2026", "31/10/2028", "Draft", "0", "0", "22/09/2026")]
    t = [M2_PS if r[0] == "CA-2026-001" else (ES2.CE["F"] if r[0] == "CA-2026-003" else None) for r in rows]
    tbl = table(["Agreement No.", "Agreement Name", "Broker / Supplier / Organisation", "Relationship Type", "Program(s)", "Effective From", "Effective To", "Status",
                 "Linked Clients", "Pricing Schedules", "Last Updated", "Actions"], [
        [a(r[0], t[i], "lnk"), a(r[1], t[i], "lnk"), r[2], r[3], r[4], r[5], r[6], status(r[7]), r[8], r[9], r[10], view_btn(t[i])] for i, r in enumerate(rows)],
        "compact", hrefs=t, check=True)
    listing = card("Commercial Agreements (56)", tbl + pager("Showing 1 – 10 of 56 agreements", ("1", "2", "3", "4", "5", "6"), rows_per="10"), icon="file",
                   acts=btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm") + menu_btn("Bulk Actions", [("download", "Export selected", None)], size="sm"),
                   hcls="plain", bcls="flush")
    cards = g("1fr 1fr 1fr 1fr", *['<a class="card" href="%s"><div class="card-b row" style="padding:18px">%s<div style="flex:1"><b class="ink" style="font-size:15px">%s</b><div class="small">%s</div></div>%s</div></a>' % (
        L(tg), ib(i, "soft", "lg"), t_, s, ic("chev-r", "blue")) for i, t_, s, tg in [
        ("dollar", "Manage Pricing Schedules", "View and manage service codes, rates, uplift and effective dates.", M2_PS),
        ("users", "View Linked Clients", "See all clients linked to commercial agreements.", AG_LINK),
        ("file", "Client Pricing Overrides", "Manage client-specific rates and exceptions.", AG_OVR),
        ("shield", "Compliance &amp; Documents", "Check signed agreements and required documents.", AG_COMP)]])
    content = head + tb + st + filt + quick + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + cards
    return shell("Commercial Agreements", content, "", "rel", "SD", M2_SRC, side=CL.sidebar_v("m2", "Relationships & Agreements"), cls="m2d", burger=True)


def m2_pricing():
    actions = btn("", None, icon="more-v") + btn("Edit Agreement", None, size="lg") + btn("New Version", None, size="lg") + btn("Back to List", M2_CA, kind="primary", size="lg", icon="arrow-l")
    head = crumbs([("Relationships &amp; Agreements", M2_DASH), ("Commercial Agreements", M2_CA), ("ABC Brokerage Agreement", None)]) + \
        '<div class="ph"><div class="ph-ic round">%s</div><div><div class="row"><h1>ABC Brokerage Agreement</h1>%s</div><p class="ink">CA-2026-001 &nbsp;&nbsp;|&nbsp;&nbsp; Broker: <a class="ink" href="%s">ABC Brokerage Pty Ltd</a> &nbsp;&nbsp;|&nbsp;&nbsp; 01/07/2026 – 30/06/2028</p></div><div class="actions">%s</div></div>' % (
            ic("file"), status("Active", ""), L(None), actions)
    tb = tabs([("Agreement Details", "", None), ("Services &amp; Pricing", "", M2_PS), ("Linked Clients", "", AG_LINK), ("Client Overrides", "", AG_OVR),
               ("Compliance &amp; Documents", "", AG_COMP), ("Renewals &amp; Versions", "", AG_REN), ("Activity History", "", AG_ACT)], "Services &amp; Pricing")
    sched = card(None, '<div class="row" style="gap:30px">%s<div><b class="ink">Pricing Schedule</b><div class="row mt-s">%s%s</div></div>%s<span class="sp"></span>%s</div>' % (
        ib("file", "soft", "lg"), sel_("Version 2 (Active)", w="190px"), pill("Active", "green", cls="lg wide"),
        "".join('<div style="padding-left:20px"><div class="small">%s</div><b class="ink" style="font-weight:500">%s</b></div>' % x for x in [
            ("Effective Period", "01/07/2026 – 30/06/2028"), ("Total Service Codes", "<b>48</b>"), ("Programs", "SAH, HCP, NDIS"), ("Last Updated", "14/10/2026 by Song Doan")]),
        btn("New Pricing Schedule", None, icon="plus")))
    filt = card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s<span class="row" style="height:34px">%s<span class="small">Show expired</span></span>%s%s</div>' % (
        '<label class="search boxed" style="flex:1">%s<input placeholder="Search by service name, code or category..."></label>' % ic("search"),
        fld("Program", sel_("All Programs", w="160px")), fld("Service Category", sel_("All Categories", w="170px")), fld("Status", sel_("All Statuses", w="160px")),
        '<span class="toggle"></span>', btn("More Filters", None, icon="filter"), btn("Reset", None, kind="ghost")))
    prog_c = {"SAH": "blue", "HCP": "purple", "NDIS": "orange"}
    rows = [("SAH", "Domestic Assistance", "Domestic Assistance - Standard", "SAH001", "Hour", "$50.00", "20%", "$60.00"),
            ("SAH", "Personal Care", "Personal Care - Standard", "SAH002", "Hour", "$60.00", "20%", "$72.00"),
            ("SAH", "Respite", "Respite Care - In Home", "SAH003", "Hour", "$70.00", "15%", "$80.50"),
            ("HCP", "Nursing", "RN - In Home Visit", "HCP101", "Hour", "$120.00", "25%", "$150.00"),
            ("HCP", "Allied Health", "Physiotherapy", "HCP102", "Hour", "$150.00", "20%", "$180.00"),
            ("NDIS", "Therapy", "Occupational Therapy", "NDIS201", "Hour", "$160.00", "20%", "$192.00"),
            ("NDIS", "Support Coordination", "Support Coordination - Level 2", "NDIS202", "Hour", "$140.00", "15%", "$161.00"),
            ("SAH", "Transport", "Client Transport - Standard", "SAH010", "KM", "$0.80", "25%", "$1.00")]
    tbl = table(["Program", "Category", "Service Name", "Service Code", "Unit", "Supplier Rate<br>(ex GST)", "Uplift %", "Agreed Rate<br>(ex GST)", "GST", "Effective From", "Effective To", "Status", "Actions"], [
        [pill(r[0], prog_c[r[0]]), '<span class="blue">%s</span>' % r[1], '<span class="blue">%s</span>' % r[2], r[3], r[4], r[5], r[6], r[7], "10%", "01/07/2026", "30/06/2028",
         status("Active"), menu_btn("Edit", [("pencil", "Edit rate", None), ("history", "View history", None)], size="xs")] for r in rows], "compact", check=True)
    listing = card("Service Pricing (48)", tbl + pager("Showing 1 – 8 of 48 services", ("1", "2", "3", "4", "5", "6"), rows_per="10"), icon="file",
                   acts=btn("Import from Template", None, icon="upload", size="sm") + btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm") +
                   btn("Add Service", None, kind="primary", icon="plus", size="sm"), hcls="plain", bcls="flush")
    calc = card("Pricing Calculation", stack(form([fld("Program", sel_("SAH")), fld("Service", sel_("Domestic Assistance - Standard (SAH001)")), fld("Service Date", date("14/10/2026"))], "1fr 2fr 1fr"),
                                             form([fld("Supplier Rate (ex GST)", inp("$50.00", ro=True)), fld("Uplift %", inp("20%")), fld("Agreed Rate (ex GST)", inp("$60.00", ro=True)), fld("GST", sel_("10%"))], "1fr 1fr 1fr 1fr"),
                                             '<div class="card tint"><div class="card-b"><b class="ink">Rate (inc GST)</b><div class="ink b" style="font-size:24px">$66.00</div></div></div>'),
                icon="file", sub="Check how the commercial rate is calculated for a service.", acts=btn("Test Pricing", None, icon="refresh", size="sm"), hcls="plain")
    hist = card("Pricing Schedule History", table(["Version", "Effective From", "Effective To", "Status", "Total Services", "Created By", "Created On", "Actions"], [
        ["V2", "01/07/2026", "30/06/2028", status("Active"), "48", "Song Doan", "14/10/2026", view_btn(M2_PS)],
        ["V1", "01/07/2024", "30/06/2026", status("Expired"), "45", "Kymia", "01/07/2024", view_btn()]], "compact"), icon="clock", acts=a("View All", None, "lnk small"), bcls="flush")
    bulk = card(None, '<div class="row">%s<div><b class="ink" style="font-size:15px">Bulk Update</b><div class="small">Update uplift %%, GST or effective dates for multiple services.</div></div><span class="sp"></span>%s</div>' % (
        ib("settings", "soft", "lg"), btn("Open Bulk Update", None, icon_r="arrow-r")))
    content = head + tb + sched + '<div class="mt"></div>' + filt + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + g("1fr 1.1fr", calc, stack(hist, bulk))
    return shell("ABC Brokerage Agreement — Services & Pricing", content, "", "rel", "SD", M2_SRC, side=CL.sidebar_v("m2", "Relationships & Agreements"), cls="m2d", burger=True)


# ---------------------------------------------------------------------------
def prototype_map(pages):
    """pages: list of (path, title, group). Rendered as a plain index (no app shell)."""
    groups = {}
    for path, title, group in pages:
        groups.setdefault(group, []).append((path, title))
    sections = []
    for group, items in groups.items():
        lis = "".join('<li><a class="lnk" href="%s">%s</a> <span class="muted xs">%s</span> <a class="xs muted u" href="%s">mockup</a></li>' % (
            L(p), t, esc(p.split("/")[-1]), L(p[:-5] + ".png")) for p, t in items)
        sections.append('<section class="card"><div class="card-h"><h3>%s</h3><div class="acts"><span class="pill blue round">%d</span></div></div><div class="card-b"><ol class="map">%s</ol></div></section>' % (
            group, len(items), lis))
    start = "".join('<a class="card" href="%s"><div class="card-b row">%s<div><b class="ink">%s</b><div class="small muted">%s</div></div></div></a>' % (
        L(t), ib(i, "soft", "lg"), ti, s) for i, ti, s, t in [
        ("enquiry", "Enquiries", "Enquiry list → detail tabs → convert", HOME),
        ("chart-box", "Estimates &amp; Proposals", "Estimates dashboard and the four estimate flows", EST_DASH),
        ("users", "Clients", "Client list and Mary Smith's client profile", CB_HOME),
        ("file", "Relationships &amp; Agreements", "Module 2 dashboards and pricing schedules", M2_DASH)])
    flows = ('<ul class="small" style="line-height:1.8;margin:0;padding-left:18px">'
             '<li><b>Client enquiry:</b> Enquiries → New Enquiry → Enquiry Type: Client Enquiry → search “Jordan Lee” → Continue with Existing Record → Verify Contact / Authority → Enquiry Reason → Enquiry Details → Review &amp; Create (ENQ-000789, linked to the client) → Enquiry Record tabs.</li>'
             '<li><b>New client:</b> New Enquiry → Client Enquiry → search with no match (or pick Create a New Record) → the new-client flow (Emily Wilson, ENQ-001246) → Enquiry Record → Convert to Client (4 steps).</li>'
             '<li><b>Supplier enquiry:</b> New Enquiry → Enquiry Type: Supplier Enquiry → search “ABC Care Services” → Continue with Existing Record → ENQ-000478 created → Enquiry Record tabs (Commercial Agreement, Fees &amp; Invoices).</li>'
             '<li><b>New supplier:</b> Supplier Enquiry → search with no match (or pick Create a New Record) → ENQ-001358 created (Sunrise Community Care) → Convert to Supplier (4 steps) → Create Related Record.</li>'
             '<li><b>Estimates:</b> Estimates dashboard → new or existing client estimate (Grace Nguyen) → Start → Services (Add Services modal) → Review → Finalise → Estimate finalised. The two commercial estimate flows (new supplier, existing supplier) follow the same steps.</li>'
             '<li><b>Client profile:</b> Clients → Mary Smith → 16 profile tabs (Funding &amp; Budgets, Billing and Client Contribution have their own sub-tabs) → Quick Interaction → Billable Service Details.</li>'
             '<li><b>Module 2:</b> Relationships &amp; Agreements → Commercial Agreements → ABC Brokerage Agreement → Linked Clients, Client Overrides, Compliance, Renewals, Activity → Client Service Agreements → CSA-2026-001.</li></ul>')
    body = ('<div style="max-width:1200px;margin:0 auto;padding:28px 20px">'
            '<div class="ph"><div class="ph-ic">%s</div><div><h1>ATS Pro Care — clickable prototype</h1><p>Every mockup in Module 1 and Module 2 rebuilt as linked HTML. Grey "Not part of this prototype" toasts mark controls with no screen behind them.</p></div></div>'
            '<div class="g" style="--cols:1fr 1fr 1fr 1fr">%s</div>%s<div class="g mt" style="--cols:1fr 1fr">%s</div></div>') % (
        ic("grid"), start, card("Suggested walkthroughs", flows, icon="arrow-r", cls="mt"), "".join(sections))
    extra = '<style>.map{margin:0;padding-left:20px;line-height:1.9}.map li::marker{color:#94a3b8;font-size:11px}</style>'
    return document("Prototype map", body, "", extra_head=extra)
