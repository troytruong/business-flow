"""Module 2 — the 2026-12 agreement mockups: the ABC Brokerage agreement tabs (Linked Clients, Client Overrides,
Compliance & Documents, Renewals & Versions, Activity History), the Client Service Agreements register and the
Client Service Agreement modal over Mary Smith's Client Contribution tab."""
from lib import *
import pages_client as CL
from pages_enq2 import overlay

M2_SRC = "Search clients, organisations, suppliers, agreements..."
AG_TABS = [("Agreement Details", None), ("Services &amp; Pricing", M2_PS), ("Linked Clients", AG_LINK), ("Client Overrides", AG_OVR),
           ("Compliance &amp; Documents", AG_COMP), ("Renewals &amp; Versions", AG_REN), ("Activity History", AG_ACT)]


def ag_page(title, active, content):
    actions = btn("", None, icon="more-v") + btn("Edit Agreement", None, size="lg") + btn("New Version", AG_REN, size="lg") + \
        btn("Back to List", M2_CA, kind="primary", size="lg", icon="arrow-l")
    head = crumbs([("Relationships &amp; Agreements", M2_DASH), ("Commercial Agreements", M2_CA), ("ABC Brokerage Agreement", None)]) + \
        ('<div class="ph"><div class="ph-ic round">%s</div><div><div class="row"><h1>ABC Brokerage Agreement</h1>%s</div><p class="ink">CA-2026-001 &nbsp;&nbsp;|&nbsp;&nbsp; '
         'Broker: <a class="ink" href="%s">ABC Brokerage Pty Ltd</a> &nbsp;&nbsp;|&nbsp;&nbsp; 01/07/2026 – 30/06/2028</p></div><div class="actions">%s</div></div>') % (
            ic("file"), status("Active", ""), L(None), actions)
    tb = tabs([(l, "", t) for l, t in AG_TABS], active)
    return shell("ABC Brokerage Agreement — " + title, head + tb + content, "", "rel", "SD", M2_SRC, side=CL.sidebar_v("m2", "Relationships & Agreements"), cls="m2d", burger=True)


def filters(search, fields, toggle=None):
    return card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s%s</div>' % (
        '<label class="search boxed" style="flex:1">%s<input placeholder="%s"></label>' % (ic("search"), search),
        "".join(fld(l, sel_(v, w="170px")) for l, v in fields),
        '<span class="row" style="height:34px"><span class="toggle"></span><span class="small">%s</span></span>' % toggle if toggle else "",
        btn("More Filters", None, icon="filter"), btn("Reset", None, kind="ghost")))


def stat_cards(items):
    """items: (icon, color, label, value, sub) — tinted cards with a solid icon tile."""
    return '<div class="stats tinted" style="--n:%d">%s</div>' % (len(items), "".join(
        '<div class="stat %s"><span class="ib %s sq lg">%s</span><div><div class="l">%s</div><div class="v">%s</div><div class="s">%s</div></div></div>' % (
            c, c, ic(i), l, v, s) for i, c, l, v, s in items))


def dl_pill(text, color):
    return pill(text, color, cls="wide")


def view_menu(target=None, label="View"):
    return menu_btn(label, [("eye", "View", target), ("pencil", "Edit", target), ("download", "Download", None)], size="xs")


# ---------------------------------------------------------------------------
def linked_clients():
    st = stat_cards([("users", "blue", "Total Linked Clients", "100", "Clients under this agreement"), ("check", "green", "Active Clients", "92", "92% of total"),
                     ("clock", "purple", "Pending Link", "3", "Awaiting activation"), ("alert", "red", "Inactive / Ended", "5", "No longer linked")])
    filt = filters("Search by client name, client ID, NDIS number...", [("Program", "All Programs"), ("Client Status", "All Statuses"), ("Override", "All Clients")],
                   "Show ended clients")
    prog = {"SAH": "blue", "HCP": "purple", "NDIS": "orange"}
    rows = [("CLT-0001", "Mary Smith", "430512384", "SAH", "01/07/2026", "Yes (3)", "Active", "CSA-2026-001", "14/10/2026"),
            ("CLT-0002", "John Nguyen", "430512385", "HCP", "01/07/2026", "No", "Active", "CSA-2026-002", "14/10/2026"),
            ("CLT-0003", "Aisha Khan", "430512386", "NDIS", "02/07/2026", "Yes (1)", "Active", "CSA-2026-003", "13/10/2026"),
            ("CLT-0004", "Robert Chan", "430512387", "SAH", "02/07/2026", "No", "Active", "CSA-2026-004", "12/10/2026"),
            ("CLT-0005", "Fatima Ali", "430512388", "HCP", "02/07/2026", "No", "Active", "CSA-2026-005", "12/10/2026"),
            ("CLT-0006", "David Lee", "430512389", "NDIS", "03/07/2026", "Yes (2)", "Active", "CSA-2026-006", "11/10/2026"),
            ("CLT-0007", "Susan Miller", "430512390", "SAH", "03/07/2026", "No", "Active", "CSA-2026-007", "10/10/2026"),
            ("CLT-0008", "Ahmed Hassan", "430512391", "HCP", "05/07/2026", "No", "Pending", "-", "09/10/2026"),
            ("CLT-0009", "Li Wei", "430512392", "NDIS", "05/07/2026", "No", "Active", "CSA-2026-008", "09/10/2026"),
            ("CLT-0010", "Emily Carter", "430512393", "SAH", "06/07/2026", "Yes (1)", "Active", "CSA-2026-009", "08/10/2026")]
    mary = lambda r: CL.P["1"] if r[0] == "CLT-0001" else None
    tbl = table(["Client ID", "Client Name", "NDIS / SA Client ID", "Program", "Link Date", "Pricing Schedule", "Client Override", "Status", "Client Service Agreement",
                 "Last Updated", "Actions"], [
        [a(r[0], mary(r), "lnk"), a(r[1], mary(r), "lnk"), '<span class="blue">%s</span>' % r[2], pill(r[3], prog[r[3]]), r[4], a("V2 (01/07/2026)", M2_PS, "lnk"),
         pill(r[5], "orange") if r[5] != "No" else "No", status(r[6]), a(r[7], CSA if r[7] != "-" else None, "lnk") if r[7] != "-" else "-", r[8],
         view_menu(mary(r))] for r in rows], "compact", check=True, hrefs=[mary(r) for r in rows])
    listing = card("Linked Clients (100)", tbl + pager("Showing 1 – 10 of 100 clients", ("1", "2", "3", "4", "5", "…", "10"), rows_per="10"), icon="file",
                   acts=btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm") + btn("Link Client", None, "primary", icon="plus", size="sm"),
                   hcls="plain", bcls="flush")
    tiles = g("1fr 1fr 1fr 1fr", *['<div class="card"><div class="card-b row top" style="padding:14px">%s<div style="flex:1"><b class="ink" style="font-size:15px">%s</b>'
                                    '<div class="small">%s</div><div class="right mt-s">%s</div></div></div></div>' % (ib(i, "soft", "lg"), t, s, btn(bl, tg, icon_r="arrow-r", size="sm"))
                                    for i, t, s, bl, tg in [
                                        ("users", "Client Linking", "Link existing clients to this commercial agreement and apply the appropriate pricing schedule.", "Link Client", None),
                                        ("file", "Client Overrides", "Manage client-specific pricing overrides for this agreement.", "View Overrides", AG_OVR),
                                        ("users", "Bulk Link Clients", "Link multiple clients at once using CSV upload.", "Upload CSV", None),
                                        ("file", "Client Service Agreements", "View and manage linked client service agreements.", "View All", CSA)]])
    return ag_page("Linked Clients", "Linked Clients", st + filt + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + tiles)


def client_overrides():
    st = stat_cards([("users", "blue", "Clients with Overrides", "12", "12% of linked clients"), ("file", "purple", "Total Override Lines", "28", "Across all clients"),
                     ("check", "green", "Active Overrides", "26", "93% of total"), ("clock", "orange", "Pending Approval", "2", "Require approval"),
                     ("alert", "red", "Expired Overrides", "0", "No expired overrides")])
    filt = filters("Search client name, client ID or service code...", [("Program", "All Programs"), ("Service Category", "All Categories"),
                                                                        ("Override Status", "All Statuses")], "Show only clients with overrides")
    clients = [("CLT-0001", "Mary Smith", "3"), ("CLT-0005", "Fatima Ali", "4"), ("CLT-0006", "David Lee", "2"), ("CLT-0010", "Emily Carter", "3"),
               ("CLT-0012", "George Tan", "1"), ("CLT-0015", "Linda Nguyen", "2"), ("CLT-0021", "Mohammed Hassan", "4"), ("CLT-0028", "Sarah Wilson", "2"),
               ("CLT-0031", "Ali Khan", "1"), ("CLT-0037", "Mei Ling", "2"), ("CLT-0040", "Nawal Zahra", "2"), ("CLT-0045", "Robert James", "2")]
    left = card("Clients (12)", table(["Client ID", "Client Name", "Override Lines"], [[a(c, None, "lnk"), n, k] for c, n, k in clients], "compact", check=True,
                                      sel=0) + pager("Showing 1 – 12 of 12 clients", ("1",)),
                icon="users", acts=btn("Add Override", None, icon="plus", size="sm"), hcls="plain", bcls="flush")
    who = '<div class="card"><div class="card-b row">%s<div style="flex:1"><b class="ink" style="font-size:16px">Mary Smith</b><div class="small">Client ID: CLT-0001 &nbsp; | &nbsp; NDIS: 430512384 &nbsp; | &nbsp; Program: SAH</div></div>%s</div></div>' % (
        av("MS", "lg"), btn("View Client", CL.P["1"], icon_r="ext"))
    ov_rows = [("SAH001", "Domestic Assistance", "Home Support", "$60.00", "$55.00", '<span class="red">-$5.00 (-8.3%)</span>', "01/07/2026", "30/06/2028", "Active", "Approved"),
               ("SAH002", "Personal Care", "Personal Care", "$72.00", "$72.00", "$0.00 (0%)", "01/07/2026", "30/06/2028", "Active", "Approved"),
               ("SAH010", "Transport", "Transport", "$1.00", "$0.80", '<span class="red">-$0.20 (-20%)</span>', "01/08/2026", "30/06/2028", "Pending", "Pending")]
    ovt = table(["Service Code", "Service Name", "Category", "Standard Rate<br>(ex GST)", "Client Override Rate<br>(ex GST)", "Difference", "Effective From", "Effective To",
                 "Status", "Approval", "Actions"], [list(r[:8]) + [status(r[8]), status(r[9]), menu_btn("Edit", [("pencil", "Edit override", None)], size="xs")] for r in ov_rows],
                "compact", check=True)
    det = card("Override Details – SAH001 Domestic Assistance", g("1.6fr 1fr",
        form([fld("Service Code", inp("SAH001", ro=True)), fld("Service Name", inp("Domestic Assistance", ro=True)), fld("Category", inp("Home Support", ro=True)),
              fld("Standard Rate (ex GST)", inp("$60.00", ro=True)), fld("Client Override Rate (ex GST)", inp("$55.00")),
              fld("Difference", '<div class="inp neg">-$5.00 (-8.3%)</div>'), fld("GST", sel_("10%")),
              fld("Effective From", date("01/07/2026")), fld("Effective To", date("30/06/2028")),
              fld("Reason for Override", ta("Agreed reduced rate for long term client as per contract addendum.", count="60/500"), span=2)], "1fr 1fr 1fr"),
        stack('<b class="ink">Approval</b>', form([fld("Status", sel_('<span class="green">Approved</span>')), fld("Approved By", inp("Song Doan", ro=True)),
                                                    fld("Approval Date", date("14/10/2026"))], "1fr 1fr 1fr"),
              fld("Notes", ta("Approved under client-specific arrangement with ABC Brokerage.", count="54/500")),
              '<div class="row" style="justify-content:flex-end">%s%s</div>' % (btn("Cancel", None), btn("Save Changes", None, "primary")))),
        icon="file", hcls="plain", cls="sub")
    hist = card("Override History – SAH001 Domestic Assistance", table(["Version", "Override Rate (ex GST)", "Effective From", "Effective To", "Status", "Approved By",
                                                                          "Approved Date", "Notes"], [
        ["2", "$55.00", "01/07/2026", "30/06/2028", status("Active"), "Song Doan", "14/10/2026", "Reduced rate as per addendum."],
        ["1", "$60.00", "01/07/2024", "30/06/2026", status("Expired"), "Kymia", "01/07/2024", "Original rate under agreement."]], "compact"), icon="clock", hcls="plain", bcls="flush")
    right = stack(who, card("Client Pricing Overrides (3)", ovt, icon="file", acts=btn("Add Override", None, icon="plus", size="sm") +
                            btn("Import from CSV", None, icon="upload", size="sm") + btn("Export", None, icon="download", size="sm") +
                            btn("Columns", None, icon="settings", size="sm"), hcls="plain", bcls="flush"), det, hist)
    return ag_page("Client Overrides", "Client Overrides", st + filt + '<div class="mt"></div>' + g("330px minmax(0,1fr)", left, right))


def compliance():
    st = stat_cards([("shield", "blue", "Compliance Status", "Compliant", "All required documents valid"), ("file", "purple", "Total Documents", "8", "6 required • 2 optional"),
                     ("check", "green", "Valid Documents", "6", "Up to date"), ("clock", "orange", "Expiring Soon", "1", "Within 60 days"),
                     ("alert", "red", "Expired / Missing", "1", "Requires action")])
    filt = filters("Search document name, type or keyword...", [("Document Type", "All Types"), ("Status", "All Statuses"), ("Expiry", "All Dates")], "Show required only")
    docs = [("Commercial Agreement - Signed", "Contract", "Yes", "01/07/2026", "30/06/2028", "Valid"), ("ABN Search Record", "Business Verification", "Yes", "01/07/2026", "-", "Valid"),
            ("Insurance Certificate - Public Liability", "Insurance", "Yes", "15/05/2026", "14/05/2027", "Valid"),
            ("Worker Compensation Certificate", "Insurance", "Yes", "10/06/2026", "09/06/2027", "Valid"),
            ("Service Provider Registration", "Registration", "Yes", "01/07/2026", "30/06/2027", "Expiring Soon"),
            ("NDIS Worker Screening Check", "Compliance", "Yes", "-", "-", "Missing"), ("Quality &amp; Safety Policy", "Policy", "No", "01/07/2026", "-", "Valid"),
            ("Bank Account Details (Remittance)", "Financial", "No", "01/07/2026", "-", "Valid")]
    sc = {"Valid": "green", "Expiring Soon": "orange", "Missing": "red"}
    tbl = table(["Document Name", "Document Type", "Required", "Issue Date", "Expiry Date", "Status", "Verified By", "Last Updated", "Actions"], [
        ['<span class="row" style="gap:6px">%s<a class="lnk" href="#">%s</a></span>' % (ic("file-pdf", "red"), d), t, '<span class="red">Yes</span>' if r == "Yes" else r, i, e,
         dl_pill(s, sc[s]), "-" if s == "Missing" else "Song Doan", "-" if s == "Missing" else "14/10/2026",
         btn("Upload", None, "primary", size="xs") if s == "Missing" else view_menu()] for d, t, r, i, e, s in docs], "compact", check=True)
    listing = card("Compliance Documents (8)", tbl, icon="file", acts=btn("Upload Document", None, icon="plus", size="sm") + btn("Request Document", None, icon="file", size="sm") +
                   btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm"), hcls="plain", bcls="flush")
    preview = card("Document Preview", '<div class="row" style="gap:8px">%s<div><a class="lnk b" href="#">Commercial Agreement - ABC Brokerage.pdf</a><div class="xs muted">245 KB</div></div></div>'
                   '<div class="pdfv"><div class="pdfbar">%s <span>1 / 8</span> <span>−</span> <span>100%%</span> <span>+</span><span class="sp"></span>%s%s</div>'
                   '<div class="pdfpg"><h4>COMMERCIAL AGREEMENT</h4><p>Between</p><b>ABC Brokerage Pty Ltd</b><p>and</p><b>Alpha Omega Aged Care Pty Ltd</b>'
                   '<p class="mt">Agreement No: CA-2026-001<br>Effective Period: 01 July 2026 – 30 June 2028</p></div></div>' % (
                       ic("file-pdf", "red"), ic("menu"), ic("download"), ic("more-v")), icon="file", acts=btn("Open in New Tab", None, icon="ext", size="sm"), hcls="plain")
    checklist = card("Compliance Checklist", table(["Requirement", "Status", "Notes"], [
        ['<span class="row" style="gap:6px">%s%s</span>' % ('<input type="checkbox" %s>' % ("" if s == "Missing" else "checked"), r),
         ('<span class="green">%s Complete</span>' % ic("check-circle")) if s != "Missing" else '<span class="red">%s Missing</span>' % ic("x-circle"), n]
        for r, s, n in [("Signed Commercial Agreement", "Complete", ""), ("ABN Verification", "Complete", ""), ("Public Liability Insurance", "Complete", ""),
                        ("Worker Compensation Insurance", "Complete", ""), ("Provider Registration (if applicable)", "Complete", ""),
                        ("NDIS Worker Screening Check", "Missing", "Required for service delivery"), ("Quality &amp; Safety Policy", "Complete", ""),
                        ("Bank Account Details", "Complete", "")]], "compact tight nowrap"), icon="list-check", acts=btn("Edit Checklist", None, size="sm"), hcls="plain", bcls="flush")
    timeline = card("Document Expiry Timeline", '<ul class="xtl">%s</ul>' % "".join(
        '<li class="%s"><i></i><span class="small b">%s</span><div><a class="lnk" href="#">%s</a><div class="red xs">Expires in %s days</div></div></li>' % (c, d, t, n)
        for c, d, t, n in [("orange", "15 May 2027", "Insurance Certificate - Public Liability", "212"), ("", "09 Jun 2027", "Worker Compensation Certificate", "237"),
                           ("", "30 Jun 2027", "Service Provider Registration", "288"), ("", "30 Jun 2028", "Commercial Agreement", "623")]),
        icon="clock", acts=a("View All", None, "lnk small"), hcls="plain")
    history = card("Document History", table(["Date", "Action", "Document", "Updated By"], [
        [d, ac, '<span class="blue">%s</span>' % doc, u] for d, ac, doc, u in [
            ("14/10/2026", "Uploaded", "Commercial Agreement - Signed", "Song Doan"), ("14/10/2026", "Verified", "ABN Search Record", "Song Doan"),
            ("14/10/2026", "Uploaded", "Insurance Certificate - Public Liability", "Song Doan"), ("14/10/2026", "Uploaded", "Worker Compensation Certificate", "Song Doan"),
            ("14/10/2026", "Uploaded", "Service Provider Registration", "Song Doan"), ("10/07/2026", "Uploaded", "Quality &amp; Safety Policy", "Kymia"),
            ("10/07/2026", "Uploaded", "Bank Account Details (Remittance)", "Kymia")]], "compact tight"), icon="file", acts=a("View All", AG_ACT, "lnk small"), hcls="plain",
        bcls="flush")
    return ag_page("Compliance & Documents", "Compliance &amp; Documents", st + filt + '<div class="mt"></div>' + g("minmax(0,1fr) 280px", listing, preview) +
                   '<div class="mt"></div>' + g("1fr 1fr 1fr", checklist, timeline, history))


def renewals():
    st = stat_cards([("calendar", "blue", "Current Version", "V2", "Effective 01/07/2026 – 30/06/2028"), ("check", "green", "Status", "Active", "Latest version in use"),
                     ("calendar", "purple", "Agreement Expiry", "30/06/2028", "248 days remaining"), ("clock", "orange", "Next Review Date", "31/12/2027", "In 69 days"),
                     ("alert", "red", "Renewal Status", "Not Started", "Renewal process due soon")])
    tl = '<div class="rtl">%s</div>' % "".join('<div class="%s"><i></i><b>%s</b><span>%s</span><small class="%s">%s</small></div>' % (c, d, t, sc, s) for c, d, t, s, sc in [
        ("green", "01/07/2026", "Agreement Start", "V2 Active", "green"), ("blue", "31/12/2027", "Next Review", "In 69 days", "green"),
        ("gray", "01/04/2028", "Renewal Preparation", "In 161 days", "green"), ("red", "30/06/2028", "Agreement Expiry", "In 248 days", "red")])
    upcoming = '<div class="card sub"><div class="card-b"><b class="ink">Upcoming Actions</b><ul class="uact">%s</ul></div></div>' % "".join(
        '<li class="%s"><input type="checkbox"><span>%s</span><span class="sp"></span><span>%s</span></li>' % (c, t, d) for t, d, c in [
            ("Review current rates and performance", "31/12/2027", ""), ("Start renewal discussions with ABC Brokerage", "01/04/2028", ""),
            ("Finalise new version (if applicable)", "31/05/2028", ""), ("Current agreement expires", "30/06/2028", "red")])
    acts = card("Renewal Actions", stack(btn("Start Renewal Process", None, "primary", icon="refresh"), btn("Create New Version", None, icon="file"),
                                         btn("Set Review Reminder", None, icon="bell")), hcls="plain", cls="sub")
    timeline = card("Renewal Timeline", g("minmax(0,1.4fr) 1fr 200px", tl, upcoming, acts), icon="file", hcls="plain")
    versions = card("Agreement Versions", table(["Version", "Effective From", "Effective To", "Status", "Pricing Schedule", "Changes Summary", "Approved By", "Approved Date",
                                                 "Created By", "Created On", "Actions"], [
        [a("V2", M2_PS, "lnk b"), "01/07/2026", "30/06/2028", status("Active"), "V2", "Revised rates for allied health, added transport...", "Song Doan", "14/10/2026",
         "Song Doan", "10/10/2026", view_menu(M2_PS)],
        [a("V1", None, "lnk b"), "01/07/2024", "30/06/2026", status("Expired"), "V1", "Initial agreement rates", "Kymia", "01/07/2024", "Kymia", "25/06/2024", view_menu()],
        [a("V0", None, "lnk b"), "Draft", "-", status("Draft"), "-", "Draft version for initial negotiation", "Song Doan", "-", "Song Doan", "15/06/2024", view_menu()]],
        "compact"), icon="file", acts=btn("New Version", None, icon="plus", size="sm") + btn("Compare Versions", None, icon="columns", size="sm") +
        btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm"), hcls="plain", bcls="flush")
    cmp_rows = [("SAH001", "Domestic Assistance", "$50.00", "$55.00", "+$5.00", "+10.0%"), ("SAH002", "Personal Care", "$65.00", "$72.00", "+$7.00", "+10.8%"),
                ("HCP101", "Nursing", "$120.00", "$150.00", "+$30.00", "+25.0%"), ("HCP102", "Physiotherapy", "$140.00", "$180.00", "+$40.00", "+28.6%"),
                ("NDIS201", "Occupational Therapy", "$150.00", "$160.00", "+$10.00", "+6.7%"), ("NDIS202", "Support Coordination", "$130.00", "$140.00", "+$10.00", "+7.7%"),
                ("SAH010", "Transport", "$0.75", "$0.80", "+$0.05", "+6.7%")]
    comparison = card("Version Comparison", table(["Service Code", "Service Name", "V1 Rate (ex GST)", "V2 Rate (ex GST)", "Change ($)", "Change (%)"], [
        list(r[:4]) + ['<span class="green">%s</span>' % r[4], '<span class="green">%s</span>' % r[5]] for r in cmp_rows], "compact tight"), icon="file",
        acts='<span class="small">Compare</span>%s<span class="small">vs</span>%s' % (sel_("V1 (01/07/2024)", w="130px"), sel_("V2 (01/07/2026)", w="130px")), hcls="plain", bcls="flush")
    info = card("Renewal Information", g("1fr 1fr", form([
        fld("Agreement Expiry Date", date("30/06/2028")), fld("Notice Period", inp("90 days")), fld("Next Review Date", date("31/12/2027")),
        fld("Renewal Status", '<div class="inp neg">Not Started</div>')], "1fr"),
        form([fld("Auto Reminder Date", sel_("Yes")), fld("Reminder Lead Time", inp("180 days")), fld("Renewal Owner", sel_("Song Doan")),
              fld("Notes", ta("Review service utilisation, client feedback and market rates before starting renewal discussions.", count="82/500"))], "1fr")),
        icon="file", acts=btn("Edit", None, icon="pencil", size="sm"), hcls="plain")
    return ag_page("Renewals & Versions", "Renewals &amp; Versions", st + '<div class="mt"></div>' + timeline + '<div class="mt"></div>' + versions +
                   '<div class="mt"></div>' + g("1.15fr 1fr", comparison, info))


def activity():
    st = stat_cards([("clock", "blue", "Total Activities", "28", "All time"), ("file", "green", "Key Updates", "8", "Versions, pricing, terms"),
                     ("users", "purple", "Client Changes", "10", "Link / unlink clients, overrides"), ("shield", "orange", "Compliance Updates", "6", "Documents, verification")])
    filt = filters("Search activity (e.g. pricing, client, document, version...)", [("Activity Type", "All Types"), ("Performed By", "All Users"), ("Date Range", "All Dates")])
    tc = {"Document": "green", "Approval": "blue", "Pricing": "purple", "Client": "blue", "Compliance": "orange", "Version": "pink", "Enquiry": "gray"}
    rows = [("14/10/2026<br>10:15 AM", "Document", "Uploaded commercial agreement", "SD", "Song Doan", "Commercial Agreement - Signed", AG_COMP, "Version 2 contract uploaded<br>(245 KB)"),
            ("14/10/2026<br>09:42 AM", "Approval", "Agreement approved", "SD", "Song Doan", "CA-2026-001", M2_PS, "Status changed to Active"),
            ("13/10/2026<br>04:20 PM", "Pricing", "Updated pricing schedule", "SD", "Song Doan", "Pricing Schedule V2", M2_PS, "Revised rates for allied health<br>(+10% average increase)"),
            ("12/10/2026<br>02:15 PM", "Client", "Linked client", "KL", "Kymia Lee", "Mary Smith (CLT-0001)", AG_LINK, "Client linked to agreement"),
            ("12/10/2026<br>02:10 PM", "Client", "Added pricing override", "KL", "Kymia Lee", "Mary Smith (CLT-0001)", AG_OVR, "3 service codes with custom rates"),
            ("10/10/2026<br>11:05 AM", "Compliance", "Uploaded insurance certificate", "SD", "Song Doan", "Insurance Certificate", AG_COMP, "Expiry: 14/05/2027"),
            ("01/10/2026<br>03:30 PM", "Version", "Created new version", "SD", "Song Doan", "Version 2", AG_REN, "Effective 01/07/2026 – 30/06/2028"),
            ("25/09/2026<br>10:12 AM", "Client", "Linked multiple clients", "SD", "Song Doan", "Bulk Upload", AG_LINK, "25 clients linked via CSV upload"),
            ("20/09/2026<br>09:18 AM", "Enquiry", "Linked commercial estimate", "SD", "Song Doan", "EST-2026-015", None, "Converted to agreement"),
            ("15/09/2026<br>04:40 PM", "Compliance", "Verified ABN", "KL", "Kymia Lee", "ABN Search Record", AG_COMP, "ABN 12 345 678 901 verified")]
    tbl = table(["", "Date &amp; Time", "Activity Type", "Description", "Performed By", "Related Record", "Details / Changes", "Actions"], [
        ['<span class="tdot %s"></span>' % tc[r[1]], r[0], pill(r[1], tc[r[1]]), r[2], '<span class="row" style="gap:6px">%s%s</span>' % (av(r[3], "sm"), r[4]),
         a(r[5], r[6] or EST_DASH, "lnk u"), '<span class="small">%s</span>' % r[7], view_menu()] for r in rows], "compact sel1")
    listing = card("Activity History (28)", tbl + pager("Showing 1 – 10 of 28 activities", ("1", "2", "3"), rows_per="10"), icon="file",
                   acts=btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm"), hcls="plain", bcls="flush")
    details = card("Activity Details", '<div class="row" style="gap:10px;margin-bottom:10px">%s<div><b class="ink">Uploaded commercial agreement</b><div class="small">14/10/2026 10:15 AM</div></div></div>' % ib("file", "green", "lg sq") +
                   kv([("Activity Type", pill("Document", "green")), ("Performed By", '<span class="row" style="gap:6px">%s<span>Song Doan<br><small>Finance Manager</small></span></span>' % av("SD", "sm")),
                       ("Related Record", a("Commercial Agreement - Signed", AG_COMP, "lnk u")), ("Description", "Uploaded commercial agreement"),
                       ("Details", "Version 2 contract uploaded (245 KB)"), ("File Name", "ABC_Brokerage_Agreement_V2.pdf"), ("File Size", "245 KB"),
                       ("Uploaded To", "Compliance &amp; Documents"), ("Visibility", "All agreement users"),
                       ("Notes", '<div class="notebox">Signed agreement received from ABC Brokerage. Includes updated pricing and terms.</div>')], k="100px") +
                   '<div class="center mt">%s</div>' % btn("Open Document", AG_COMP, icon="ext"), acts='<a class="x" href="#">%s</a>' % ic("x"), hcls="plain")
    return ag_page("Activity History", "Activity History", st + filt + '<div class="mt"></div>' + g("minmax(0,1fr) 300px", listing, details))


# ---------------------------------------------------------------------------
def csa_register():
    actions = btn("", None, icon="more-v", size="lg") + btn("New Client Service Agreement", None, kind="primary lg", icon="plus")
    head = crumbs([("Relationships &amp; Agreements", M2_DASH), ("Client Service Agreements", None)]) + page_head(
        "Client Service Agreements", "Manage client-specific service agreements and funding arrangements", "file", actions, round_icon=True)
    tb = tabs([("Overview", "", M2_DASH), ("Commercial Agreements", "", M2_CA), ("Client Service Agreements", "", CSA)], "Client Service Agreements")
    st = stat_cards([("users", "blue", "Total Client Agreements", "320", "Across all programs"), ("check", "green", "Active Agreements", "276", "86% of total"),
                     ("clock", "orange", "Expiring in 60 Days", "18", "Require review"), ("alert", "red", "Expired Agreements", "12", "Require action")])
    filt = filters("Search by client name, client ID, agreement no...", [("Program", "All Programs"), ("Agreement Status", "All Statuses"), ("Funding Type", "All Types"),
                                                                         ("Effective Date", "All Dates")])
    rows = [("CSA-2026-001", "Mary Smith", "CLT-0001", "HCP", "Package", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-002", "Fatima Ali", "CLT-0005", "NDIS", "Plan Managed", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-003", "David Lee", "CLT-0006", "CHSP", "Program", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-004", "Emily Carter", "CLT-0010", "HCP", "Package", "15/06/2026", "14/06/2027", "Active"),
            ("CSA-2026-005", "George Tan", "CLT-0012", "SAH", "Commonwealth", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-006", "Linda Nguyen", "CLT-0015", "NDIS", "Self Managed", "01/07/2026", "30/06/2027", "Expiring"),
            ("CSA-2026-007", "Mohammed Hassan", "CLT-0021", "HCP", "Package", "01/08/2026", "31/07/2027", "Active"),
            ("CSA-2026-008", "Sarah Wilson", "CLT-0028", "CHSP", "Program", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-009", "Ali Khan", "CLT-0031", "NDIS", "Plan Managed", "01/07/2026", "30/06/2027", "Active"),
            ("CSA-2026-010", "Mei Ling", "CLT-0037", "HCP", "Package", "01/07/2026", "30/06/2027", "Expired")]
    tgt = [CSA_M if r[0] == "CSA-2026-001" else None for r in rows]
    tbl = table(["Agreement No.", "Client Name", "Client ID", "Program", "Funding Type", "Effective From", "Effective To", "Status", "Actions"], [
        [a(r[0], tgt[i], "lnk u"), '<span class="blue">%s</span>' % r[1], r[2], r[3], r[4], '<span class="blue">%s</span>' % r[5], r[6], status(r[7]), view_menu(tgt[i])]
        for i, r in enumerate(rows)], "compact sel1", check=True, hrefs=tgt)
    listing = card("Client Service Agreements (320)", tbl + pager("Showing 1 – 10 of 320 agreements", ("1", "2", "3", "4", "5", "…", "32"), rows_per="10"), icon="file",
                   acts=btn("Export", None, icon="download", size="sm") + btn("Columns", None, icon="settings", size="sm"), hcls="plain", bcls="flush")
    pair = lambda k1, v1, k2, v2: '<div class="kv4"><span>%s</span><b>%s</b><span>%s</span><b>%s</b></div>' % (k1, v1, k2, v2)
    details = card("Agreement Details", (
        '<div class="row" style="gap:12px">%s<div style="flex:1"><b class="ink" style="font-size:16px">Mary Smith</b><div class="small">CLT-0001 &nbsp;|&nbsp; NDIS: 430512384</div></div>%s</div>'
        % (av("MS", "lg"), btn("View Client", CL.P["1"], icon_r="ext", size="sm")) +
        '<h4 class="sh4">Agreement Information</h4>' + pair("Agreement No.", "CSA-2026-001", "Program", "HCP") + pair("Funding Type", "Package", "Status", status("Active", "")) +
        pair("Effective From", "01/07/2026 " + ic("calendar"), "Effective To", "30/06/2027 " + ic("calendar")) + pair("Agreement Owner", "Song Doan", "Created Date", "14/10/2026") +
        '<h4 class="sh4">Service Summary</h4><div class="g" style="--cols:1fr 1fr 1fr">%s</div>' % "".join(
            '<div class="mstat"><small>%s</small><b>%s</b><span>%s</span></div>' % x for x in [("Approved Services", "12", "Service codes"),
                                                                                               ("Monthly Budget", "$8,950", "Total package value"),
                                                                                               ("Client Contribution", "$1,200", "Monthly estimate")]) +
        '<h4 class="sh4">Linked Records</h4><div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
            '<div class="mstat"><small>Commercial Agreement</small><a class="lnk u b" href="%s">CA-2026-001</a><span>ABC Brokerage Pty Ltd</span></div>' % L(M2_PS),
            '<div class="mstat"><small>Funding Plan</small><a class="lnk u b" href="%s">FP-2026-015</a><span>HCP Package Plan</span></div>' % L(CL.P["6.4"])) +
        '<h4 class="sh4">Notes</h4>' + ta("Client-specific arrangement under ABC Brokerage. Includes customised services and client contribution.", count="84/500")),
        acts=btn("Edit", CSA_M, icon="pencil", size="sm") + btn("", None, icon="more-v", size="sm") + '<a class="x" href="#">%s</a>' % ic("x"), hcls="plain")
    content = head + tb + st + filt + '<div class="mt"></div>' + g("minmax(0,1fr) 470px", listing, details)
    return shell("Client Service Agreements", content, "", "rel", "SD", M2_SRC, side=CL.sidebar_v("m2", "Relationships & Agreements"), cls="m2d", burger=True)


def csa_modal():
    boxes = [("blue", "Agreed Budget", "$4,000"), ("purple", "Claimed So Far", "$2,800"), ("orange", "Outstanding Bills<br>Not Yet Claimed", "$500"),
             ("green", "Projected Remaining", "$700")]
    top = '<div class="csab">%s<div class="csab-f">%s<div><small>Forecast Status:</small><b>Within Budget</b><p>If all current outstanding bills are claimed, an estimated $700 will remain.</p></div></div></div>' % (
        "".join('<div class="%s"><small>%s</small><b>%s</b></div>' % b for b in boxes), '<span class="ib green lg">%s</span>' % ic("check"))
    info = '<div class="infobar">%sProjected Remaining = Agreed Budget − Claimed So Far − Outstanding Bills Not Yet Claimed.</div>' % ic("info")
    svc = [("PC-001", "Personal Care", "3 x week", "$1,500", "$1,100", "$200", "$200", "Within Budget"), ("DA-001", "Domestic Assistance", "1 x week", "$1,200", "$900", "$200", "$100", "Low Balance"),
           ("TR-001", "Transport", "Fortnightly", "$700", "$500", "$100", "$100", "Low Balance"), ("AH-001", "Physiotherapy", "1 x month", "$600", "$300", "$0", "$300", "Within Budget")]
    sc = {"Within Budget": "green", "Low Balance": "orange"}
    t1 = table(["Service Code", "Service Name", "Frequency", "Agreed", "Claimed So Far", "Outstanding Bills", "Projected Remaining", "Status"],
               [list(r[:7]) + [dl_pill(r[7], sc[r[7]])] for r in svc], "compact bordered",
               foot=["", "", "<b>Total</b>", "<b>$4,000</b>", "<b>$2,800</b>", "<b>$500</b>", "<b>$700</b>", ""])
    t2 = table(["Invoice No.", "Supplier", "Service Code", "Invoice Date", "Amount", "Claim Status"], [
        [n, s, c, d, amt, dl_pill("Not Yet Claimed", "orange")] for n, s, c, d, amt in [("INV-20451", "HealthAid Pty Ltd", "PC-001", "18 Sep 2026", "$200"),
                                                                                          ("INV-20472", "HomeCare Supplies", "DA-001", "22 Sep 2026", "$200"),
                                                                                          ("INV-20490", "Transit Solutions", "TR-001", "25 Sep 2026", "$100")]], "compact bordered")
    inner = ('<div class="ovh"><div><h2>Client Service Agreement</h2><p class="ink" style="font-size:14px">Mary Smith · CSA-2026-001 · Support at Home (SAH) &nbsp;%s</p>'
             '<p>Effective 01 Jul 2026 – 30 Jun 2027 · Version 2 · Signed <b>25 Jun 2026</b></p></div><a class="x" href="%s">%s</a></div>'
             '<div class="ovb">%s%s<div class="row between mt"><h3 class="ink" style="margin:0">Agreed Services &amp; Budget Position</h3>%s</div>%s'
             '<h3 class="ink" style="margin:8px 0 0">Outstanding Bills Waiting to be Claimed</h3>%s</div>'
             '<div class="ovf">%s%s%s</div>') % (
        status("Active", ""), L(CL.P["9.1"]), ic("x"), top, info, inp("", "Search service name or code...", icon="search", w="250px"), t1, t2,
        btn("View Full Agreement", CSA), btn("View Services", CL.P["5"]), btn("Close", CL.P["9.1"], "primary"))
    page = CL.cc_all()
    return page.replace("</main>", overlay(inner, "modal", "min(1000px, 64vw)") + "</main>", 1).replace("<title>", "<title>Client Service Agreement — ", 1)
