"""Client & Identity Backbone — the Clients list and Mary Smith's client profile (CL-000123).

Each profile tab is its own mockup. They share one header and one tab bar here, so the profile
reads as a single screen; the tab bar is the union of the (slightly different) tab rows the
mockups show. `Client 11.png` is a byte-identical copy of the Enquiries "Internal Notes" mockup, so
internal_notes() renders that layout for Mary Smith rather than an enquiry page.
"""
from lib import *

SRC_LONG = "Search clients by name, client ID, participant/NDIS number, phone number or representative name..."
SRC = "Search clients, services, documents..."
TIMER = 18 * 60 + 42  # the "Mary Smith · 00:18:42" interaction timer on the mockups

P = {k: CBC + "Client %s.html" % k for k in (
    "1", "2", "3", "4", "5", "6.1", "6.2", "6.2.1", "6.3", "7", "7.1", "7.2", "7.3", "8",
    "9.1", "9.2", "9.4", "9.5", "9.6", "10", "11", "12", "13", "14")}
P.update({k: CBC + "client %s.html" % k for k in ("6.4", "6.5", "9.3")})
QI1 = CQI + "Quick interaction 1.html"
QI2 = CQI + "Quick interaction 2.html"
CV1 = ENC + "7.1.html"  # New client enquiry (Emily Wilson) — Convert to Client, step 1

COLORS = {
    "Active": "green", "Inactive": "gray", "Ended": "gray", "On Track": "green", "Watch": "yellow",
    "Reserved": "blue", "Partially Invoiced": "yellow", "Fully Used": "gray", "Released": "green",
    "Executed": "green", "Draft": "yellow", "Cancelled": "red", "Superseded": "gray",
    "Paid": "green", "Partially Paid": "yellow", "Unpaid": "red", "Claimed": "green", "Not Claimed": "red",
    "Partially Claimed": "yellow", "Linked": "green", "Partial": "yellow", "Not Linked": "red",
    "Applied": "green", "Processed": "green", "Closed": "green", "Open": "blue", "On Hold": "red",
    "Fully Invoiced": "green", "Not Invoiced": "red", "Pending": "yellow", "Reconciled": "green",
    "Ready": "blue", "Submitted": "blue", "Normal": "blue", "Adjusted": "orange", "Amendment": "orange",
    "Waiting for SA": "orange", "Not Ready": "gray", "Adjustment": "orange", "Invoiced": "blue",
    "Review": "yellow", "Additional Invoice Required": "red", "Contribution Reduction Required": "blue",
    "No Invoice Required": "gray", "Review Required": "yellow", "Credit Required": "blue",
    "Reclaim from SA": "blue", "Invoice Client": "yellow", "Ready to Invoice": "green",
    "Queued for Reclaim": "blue", "Issued": "green", "Reissued": "blue", "Verified": "green",
    "Pending Review": "yellow", "Expiring Soon": "orange", "Archived": "gray", "Missing": "red",
    "Not Requested": "gray", "Not Required": "gray", "Compliant": "green", "On Leave": "orange",
    "Pending Onboarding": "orange", "Exiting": "gray", "Yes": "green", "No": "red", "Current": "green",
    "Completed": "gray", "Declined": "red", "Connected": "green", "Not Applicable": "gray",
}


def st(text, cls="wide"):
    if text in ("N/A", "-", "–", ""):
        return text
    return pill(text, COLORS.get(text, STATUS_COLORS.get(text, "gray")), cls=cls)


def money(v):
    """Colour signed amounts: '-$200.00' red, '+$20.00' green."""
    if v.startswith("-"):
        return '<span class="red">%s</span>' % v
    if v.startswith("+"):
        return '<span class="green">%s</span>' % v
    return v


def kebab(items):
    rows = "".join("<hr>" if it is None else '<a href="%s">%s%s</a>' % (L(it[2]), ic(it[0]), it[1]) for it in items)
    return '<div class="menu-wrap"><a class="btn icon lg" href="#" data-menu title="More actions">%s</a><div class="menu">%s</div></div>' % (
        ic("more-v"), rows)


def view_btn(target=None):
    return menu_btn("View", [("eye", "View", target), ("pencil", "Edit", target)], size="xs")


def scard(icon, color, label, value, sub, target=None, vcls=""):
    """White stat card with a solid coloured icon; a link when target is set."""
    icol = "" if color == "blue" else color
    inner = '<span class="ib %s lg">%s</span><div><div class="l">%s</div><div class="v %s">%s</div><div class="s">%s</div></div>' % (
        icol, ic(icon), label, vcls, value, sub)
    if target:
        return '<a class="stat" href="%s">%s<span class="sp"></span>%s</a>' % (L(target), inner, ic("chev-r", "blue"))
    return '<div class="stat">%s</div>' % inner


def scards(*cards):
    return '<div class="stats" style="--n:%d">%s</div>' % (len(cards), "".join(cards))


def kpi(label, value, sub, color, target=None, on=False):
    tag = "a" if target else "div"
    href = (' href="%s"' % L(target)) if target else ""
    return '<%s class="kpi %s %s"%s><div class="l">%s</div><div class="v">%s</div><div class="s">%s</div></%s>' % (
        tag, color, "on" if on else "", href, label, value, sub, tag)


def kpis(*items):
    return '<div class="kpis" style="--n:%d">%s</div>' % (len(items), "".join(items))


def metrics(items):
    cells = "".join("<div><span>%s</span><b>%s</b><small>%s</small></div>" % it for it in items)
    return '<div class="metrics" style="--n:%d">%s</div>' % (len(items), cells)


def usage(rows, lw="150px"):
    """rows: (label, pct, color, amount, pct_text)"""
    return '<div class="use">%s</div>' % "".join(
        '<div class="use-row" style="--lw:%s"><span>%s</span>%s<span class="right">%s</span><span class="right muted">%s</span></div>' % (
            lw, l_, progress(p, c), amt, pt) for l_, p, c, amt, pt in rows)


def bar(pct, color="var(--primary)"):
    return '<div class="row">%s</div>' % progress(pct, color)


def link_chips(items, on):
    return '<div class="chips solid">%s</div>' % "".join(
        '<a class="chip %s" href="%s">%s</a>' % ("on" if l_ == on else "", L(t), l_) for l_, t in items)


def search_box(ph, w="260px"):
    return '<label class="search boxed" style="width:%s">%s<input placeholder="%s"></label>' % (w, ic("search"), esc(ph))


def bar_row(*parts):
    return '<div class="row wrap" style="align-items:flex-end;padding:10px 12px">%s</div>' % "".join(parts)


def fsel(label, value, w="150px"):
    return fld(label, sel_(value, w=w))


def num_steps(items):
    """items: (color, title, text)"""
    return '<ol class="num-steps">%s</ol>' % "".join(
        '<li><span style="background:%s">%d</span><div><b>%s</b>%s</div></li>' % (c, i, t, s) for i, (c, t, s) in enumerate(items, 1))


def doc_link(name, target=None):
    color = "blue" if name.endswith((".docx", ".xlsx")) else ("t-gray" if name.endswith(".zip") else "red")
    icon = "file" if name.endswith((".docx", ".xlsx", ".zip")) else "file-pdf"
    return '<span class="row" style="gap:8px"><span class="%s">%s</span>%s</span>' % (color, ic(icon), a(name, target, "lnk") if target else name)


# ---------------------------------------------------------------------------
# App chrome: the mockups use three different sidebars and two top bars
# ---------------------------------------------------------------------------
# "sd"  — SD Case Management (Clients list, Client 1–5, Quick interaction 1–2)
# "ats" — ATS Pro Care (Client 6.1 onwards)
# "enq" — ATS Pro Care enquiry sidebar (Client 11 is a copy of the Enquiries notes screen)
BRANDS = {"sd": ("SD Case Management", "People. Funding. Better Care."), "ats": ("ATS Pro Care", "ATS Tech Zone"),
          "enq": ("ATS Pro Care", "ATS Tech Zone")}
SIDEBARS = {
    "sd": [("Dashboard", "home", INDEX), ("PEOPLE", True), ("Clients", "user", CB_HOME), ("Enquiries", "user", HOME),
           ("Care Partners", "handshake", None), ("Workers", "user", None), ("Providers & Suppliers", "user", None),
           ("PLANNING", True), ("Calculator", "calendar", CALC), ("Estimates", "target", EST_LIST), ("Service Agreements", "target", M2_DASH),
           ("Funding Plans", "target", None), ("OPERATIONS", True), ("Tickets", "calendar", None), ("Roster & Workforce", "calendar", None),
           ("Invoices & Claims", "list", None), ("Client Contributions", "coins", None), ("Documents", "file", None),
           ("REPORTS", True), ("Reports & Insights", "report", None), ("ADMIN", False), ("Settings", "settings", None)],
    "ats": [("Dashboard", "home", INDEX), ("PEOPLE", True), ("Clients", "user", CB_HOME), ("Organisations / Suppliers", "user", None),
            ("Brokers / Intermediaries", "building", None), ("Enquiries", "user", HOME), ("Care Partners", "tag", None),
            ("Workers", "user", None), ("BUSINESS", False), ("Estimates & Proposals", "file", EST_HOME),
            ("Service Agreements", "columns", M2_DASH), ("Funding Plans", "file", None), ("SERVICES", False),
            ("Service Catalogue", "calendar", None), ("Allied Health", "heart-pulse", None), ("OPERATIONS", False),
            ("Tickets", "calendar", None), ("Roster & Workforce", "calendar", None), ("Invoices & Claims", "list", None),
            ("Client Contributions", "coins", None), ("REPORTS", False), ("Reports & Insights", "report", None), ("ADMIN", False),
            ("Settings", "settings", None)],
    "enq": [("Dashboard", "home", INDEX), ("PEOPLE", True), ("Clients", "users", CB_HOME), ("Enquiries", "user", HOME),
            ("Care Partners", "handshake", None), ("Workers", "worker", None), ("Providers & Suppliers", "user", None),
            ("PLANNING", True), ("Calculator", "calc", CALC), ("Estimates", "chart-box", EST_LIST), ("Funding Plans", "file-dollar", None),
            ("Service Agreements", "clipboard", M2_DASH), ("SERVICES", True), ("Service Catalogue", "list", None),
            ("Equipment & AT", "accessibility", None), ("Transport", "car", None), ("Home Modifications", "home", None),
            ("OPERATIONS", True), ("Tickets", "ticket", None), ("Roster & Workforce", "calendar", None),
            ("Invoices & Claims", "receipt", None), ("Client Contributions", "coins", None), ("REPORTS", True),
            ("Reports & Insights", "report", None), ("ADMIN", False), ("Settings", "settings", None)],
}
# Older single-screen mockups each draw their own sidebar too
_OPS = [("OPERATIONS", True), ("Tickets", "ticket", None), ("Roster & Workforce", "calendar", None), ("Invoices & Claims", "receipt", None),
        ("Client Contributions", "coins", None), ("REPORTS", True), ("Reports & Insights", "report", None), ("ADMIN", False), ("Settings", "settings", None)]
_SVC = [("SERVICES", True), ("Service Catalogue", "list", None), ("Allied Health", "heart-pulse", None)]
SIDEBARS.update({
    # Module 2 (every Relationships & Agreements screen): the "ats" sidebar plus Relationships & Agreements
    "m2": [("Dashboard", "home", INDEX), ("PEOPLE", True), ("Clients", "user", CB_HOME), ("Organisations / Suppliers", "user", None),
           ("Brokers / Intermediaries", "building", None), ("Enquiries", "user", HOME), ("Care Partners", "tag", None), ("Workers", "user", None),
           ("BUSINESS", False), ("Relationships & Agreements", "file", M2_DASH), ("Estimates & Proposals", "file", EST_HOME),
           ("Service Agreements", "columns", M2_DASH), ("Funding Plans", "file", None)] + _SVC + _OPS,
    # Estimates/Estimate 1 (SD Case Management brand)
    "est1": [("Dashboard", "home", INDEX), ("PEOPLE", True), ("Clients", "users", CB_HOME), ("Enquiries", "user", HOME),
             ("Care Partners", "handshake", None), ("Workers", "user", None), ("Providers & Suppliers", "user", None),
             ("PLANNING", True), ("Calculator", "calc", CALC), ("Estimates", "chart-box", EST_LIST)] + _SVC + _OPS,
    # Estimates/Estimate 2 (Estimates & Proposals front page)
    "est2": [("Dashboard", "home", INDEX), ("PEOPLE", False), ("Clients", "users", CB_HOME), ("Enquiries", "user", HOME),
             ("Care Partners", "handshake", None), ("Workers", "user", None), ("Brokers / Intermediaries", "user", None),
             ("Suppliers / Organisations", "building", None), ("PLANNING", False), ("Estimates & Proposals", "file", EST_HOME),
             ("Funding Plans", "file-dollar", None), ("Service Agreements", "clipboard", M2_DASH)] + _SVC + _OPS,
})
BRANDS.update({"m2": BRANDS["ats"], "est1": BRANDS["sd"], "est2": ("ATS Pro Care", "People. Funding. Better Care.")})
HELP = {"sd": ("View our guide or contact support.", False), "ats": ("View user guide or contact support.", True),
        "enq": ("View user guide or contact support.", True), "m2": ("View user guide or contact support.", True),
        "est1": ("View user guide or contact support.", True), "est2": ("View user guide or contact support.", True)}


def sidebar_v(variant, active, help_text=None):
    name, tag = BRANDS[variant]
    out = ['<aside class="sidebar v" data-v="%s"><div class="brand"><div class="brand-logo">%s</div><div><b>%s</b><small>%s</small></div></div><nav class="nav">' % (
        variant, ic("logo"), name, tag)]
    for entry in SIDEBARS[variant]:
        if len(entry) == 2:
            out.append('<div class="nav-section">%s%s</div>' % (entry[0], ic("chev-u") if entry[1] else ""))
            continue
        label, icon, target = entry
        badge = '<span class="badge">5</span>' if label == "Tickets" else ""
        out.append('<a class="nav-item%s" href="%s">%s%s%s</a>' % (" active" if label == active else "", L(target), ic(icon), esc(label), badge))
    text, button = HELP[variant]
    out.append('</nav><div class="help"><div class="help-head">%s<div><b>Need help?</b><p>%s</p></div></div>%s</div></aside>' % (
        ic("headset"), help_text or text, '<a class="btn" href="#">Contact Support</a>' if button else ""))
    return "".join(out)


def topbar_v(variant, timer=False, burger=False):
    search = SRC_LONG if variant == "sd" else (SRC if variant == "ats" else "Search clients, enquiries, services, documents...")
    t = ""
    if timer:
        t = '<span class="timer" data-timer="%d">%s Mary Smith - <b>%02d:%02d:%02d</b></span>' % (
            TIMER, ic("clock"), TIMER // 3600, TIMER % 3600 // 60, TIMER % 60)
    return ('<header class="topbar">%s<label class="search" style="width:%s">%s<input type="search" placeholder="%s"></label>'
            '<span class="sp"></span>%s<a class="bell" href="#">%s<span>3</span></a>'
            '<div class="user">%s<div><b>Song Doan</b><small>Finance Manager</small></div></div>%s%s</header>') % (
        '<a class="burger" href="#">%s</a>' % ic("menu") if burger else "", "560px" if variant == "sd" else "470px",
        ic("search"), esc(search), sel_("All Programs", w="170px"), ic("bell"), av("SD"), t, ic("chev-d"))


def app(title, content, variant="ats", active="Clients", timer=False, burger=False, help_text=None, extra_js="", zoom=""):
    body = sidebar_v(variant, active, help_text) + '<main class="main">' + topbar_v(variant, timer, burger) + \
        '<div class="content dense%s%s">' % ("" if variant == "sd" else " ats", " " + zoom if zoom else "") + content + "</div></main>"
    return document(title, body, "", "shell", extra_js=extra_js)


# ---------------------------------------------------------------------------
# Profile header and tabs — each mockup has its own tab row
# ---------------------------------------------------------------------------
TAB_TARGETS = {"Overview": P["1"], "Identity": P["2"], "Identify": P["2"], "Intersections": None, "Programs": P["3"], "Care Plan": P["4"], "Services": P["5"],
               "Funding & Budgets": P["6.1"], "Relationships & Agreements": P["6.3"], "Billing": P["7"],
               "Billing & Contributions": P["7"], "Purchase Orders": P["8"], "Client Contribution": P["9.1"],
               "Representatives & Consent": P["10"], "Prepared Representatives & Consent": P["10"], "Interactions": None,
               "Internal Notes": P["11"], "Documents": P["12"], "Care Team": P["13"], "Statements": P["14"], "History": None,
               "Notes": P["11"], "Contacts": P["10"]}
_BASE = ["Overview", "Identity", "Programs", "Care Plan", "Services", "Funding & Budgets"]
TABSETS = {
    "sd": _BASE + ["Billing & Contributions", "Representatives & Consent", "Interactions", "Internal Notes", "Documents", "Care Team", "History"],
    "fund": _BASE + ["Relationships & Agreements", "Billing", "Client Contribution", "Representatives & Consent", "Interactions",
                     "Documents", "Care Team", "Statements", "History"],
    "bill": _BASE + ["Billing", "Client Contribution", "Representatives & Consent", "Interactions", "Internal Notes", "Documents", "Care Team", "History"],
    "po": _BASE + ["Billing", "Purchase Orders", "Client Contribution", "Representatives & Consent", "Internal Notes", "Documents", "Care Team", "History"],
    "rep": _BASE + ["Billing", "Purchase Orders", "Client Contribution", "Prepared Representatives & Consent", "Internal Notes", "Documents",
                    "Care Team", "History"],
    "docs": _BASE + ["Billing", "Purchase Orders", "Client Contribution", "Representatives & Consent", "Interactions", "Internal Notes",
                     "Documents", "Care Team", "History"],
    "team": _BASE + ["Billing", "Client Contribution", "Representatives & Consent", "Internal Notes", "Internal Notes", "Documents", "Care Team", "History"],
    "stmt": _BASE + ["Billing", "Client Contribution", "Representatives & Consent", "Interactions", "Internal Notes", "Documents", "Care Team",
                     "Statements", "History"],
    "qi": ["Overview", "Care Plan", "Services", "Funding & Budgets", "Documents", "Notes", "Contacts", "History"],
}
# Text the mockups draw differently (reproduced as drawn): "Identify", "Intersections", a repeated "History".
_IDF = ["Overview", "Identify"] + _BASE[2:]
_PO = ["Billing", "Purchase Orders", "Client Contribution", "Representatives & Consent", "Internal Notes", "Documents", "Care Team", "History"]
TABSETS.update({
    "bill71": [t if t != "Interactions" else "Intersections" for t in TABSETS["bill"]],
    "po_idf": _IDF + _PO,
    "po_idf2": _IDF + _PO + ["History"],
    "po_id2": _BASE + _PO + ["History"],
    "rep": _IDF + ["Billing", "Purchase Orders", "Client Contribution", "Prepared Representatives & Consent", "Internal Notes", "Documents",
                   "Care Team", "History"],
})


def tab_row(labels, active, cls="client-tabs", targets=TAB_TARGETS):
    out = []
    for label in labels:
        t = targets.get(label)
        out.append('<a class="%s" href="%s">%s</a>' % ("on" if label == active else "", L(t) if t else "#", esc(label)))
    if cls == "client-tabs":
        cls += " n%d" % len(labels)
    return '<nav class="tabs %s">%s</nav>' % (cls, "".join(out))


def sub_tabs(labels, active, targets):
    return tab_row(labels, active, "sub", targets)


def cpager(text, pages=("1",), rows=None, label=False, center=False):
    """Pager laid out as each mockup draws it: text · pages · (Rows per page) size select."""
    ps = '<span>%s</span>%s<span>%s</span>' % (ic("chev-l"), "".join(
        '<span class="%s">%s</span>' % ("on" if p == pages[0] else "", p) for p in pages), ic("chev-r"))
    size = ('<span class="row">%s%s</span>' % ("Rows per page " if label else "", sel_(rows, w="74px"))) if rows else ""
    if center:
        return '<div class="pager"><span>%s</span><span class="sp"></span><div class="pages">%s</div><span class="sp"></span>%s</div>' % (text, ps, size)
    return '<div class="pager"><span>%s</span><span class="sp"></span><div class="pages">%s</div>%s</div>' % (text, ps, size)


META = [("Client ID", "CL-000123"), ("NDIS / Participant No.", "4301 5678 9012"), ("Date of Birth", "14 Mar 1948 (76)"),
        ("Primary Program", "Support at Home (SAH)"), ("Care Manager", "John Smith"), ("Location", "Sydney, NSW")]

CLIENT_MENU = [("pencil", "Edit client details", P["2"]), ("calc", "Create estimate", ENE + "1.html"),
               ("file", "Generate statement", P["14"]), ("users", "Manage care team", P["13"]), None,
               ("history", "View enquiry and conversion", CV1)]


def header(meta=META):
    m = "".join("<div><span>%s</span><b>%s</b></div>" % kv_ for kv_ in meta)
    acts = btn("Quick Interaction", QI1, kind="primary lg", icon="plus") + kebab(CLIENT_MENU)
    return ('<a class="back" href="%s">%s Back to Clients</a>' % (L(CB_HOME), ic("chev-l")) +
            '<div class="eh">%s<div class="eh-main"><div class="eh-title"><h1>Mary Smith</h1>%s</div><div class="meta">%s</div></div>'
            '<div class="eh-acts">%s</div></div>' % (av("MS", "xl"), pill("Active", "green", cls="lg"), m, acts))


def page(title, active, body, tabset, variant="ats", timer=False, burger=False, help_text=None, extra_js="", zoom=""):
    content = header() + tab_row(TABSETS[tabset], active.replace("&amp;", "&")) + body
    if variant == "sd" and not zoom:
        zoom = "z-lg"  # the SD Case Management profile mockups are drawn at a larger scale
    return app("Mary Smith — " + title, content, variant, "Clients", timer, burger, help_text, extra_js, zoom)


FUND_T = {"Funding Overview": P["6.1"], "Budget Plan": P["6.2"], "Estimates": P["6.3"], "Funding Plans": P["6.4"],
          "Actual vs Plan": P["6.5"], "Funding Movements": P["6.1"]}
FUND = ["Funding Overview", "Budget Plan", "Estimates", "Funding Plans", "Actual vs Plan"]


def fund_tabs(active, extra=()):
    return sub_tabs(FUND + list(extra), active, FUND_T)


BILL_T = {"Invoices": P["7"], "Invoice Transactions": P["7.1"], "Transaction Details": P["7.1"], "Payments": None,
          "Adjustments": P["7.2"], "Adjustments & Credits": P["7.2"], "Amendments": P["7.3"], "Statement History": P["14"]}
# Each billing mockup draws its own sub-tab row.
BILL = {"Invoices": ["Invoices", "Invoice Transactions", "Adjustments & Credits", "Amendments", "Statement History"],
        "Transaction Details": ["Invoices", "Transaction Details", "Payments", "Adjustments & Credits", "Amendments", "Statement History"],
        "Adjustments": ["Invoices", "Invoice Transactions", "Adjustments", "Statement History"],
        "Amendments": ["Invoices", "Invoice Transactions", "Adjustments", "Amendments", "Statement History"]}


def bill_tabs(active):
    return sub_tabs(BILL[active], active, BILL_T)


# ---------------------------------------------------------------------------
# Clients list
# ---------------------------------------------------------------------------
CLIENT_ROWS = [
    ("MS", "Mary Smith", "0412 345 678", "CL-000123", "ACR12345678", "Aged Care ID", "Support at Home (SAH)", "Pending Onboarding", "John Smith", "Sydney", "Complete payment setup", ("red", "Payment setup required")),
    ("JD", "John Davis", "0401 234 567", "CL-000124", "4301 5678 9012", "NDIS No.", "NDIS", "Active", "Linda Brown", "Melbourne", "Schedule service agreement", None),
    ("SP", "Sarah Patel", "0433 987 654", "CL-000125", "4321 8765 4321", "NDIS No.", "Support at Home (SAH)", "Active", "Meena George", "Brisbane", "Review care plan", None),
    ("RJ", "Robert Johnson", "0408 976 543", "CL-000126", "ACR87654321", "Aged Care ID", "Private Services", "On Hold", "Karen Ali", "Sydney", "Follow up client", ("orange", "Missing consent form")),
    ("EC", "Emily Chen", "0420 111 222", "CL-000127", "4310 2345 6789", "NDIS No.", "Support at Home (SAH)", "Active", "James Wilson", "Perth", "Schedule review", None),
    ("DL", "Daniel Lee", "0418 333 444", "CL-000128", "ACR23456789", "Aged Care ID", "NDIS", "Pending Onboarding", "Sarah Turner", "Melbourne", "Complete government verification", ("red", "Gov verification pending")),
    ("AT", "Anne Taylor", "0405 222 111", "CL-000129", "4321 1111 2222", "NDIS No.", "Private Services", "Active", "Chris Nguyen", "Adelaide", "Set up regular services", None),
    ("MH", "Michael Harris", "0417 555 888", "CL-000130", "ACR99887766", "Aged Care ID", "Support at Home (SAH)", "Exiting", "Linda Brown", "Brisbane", "Prepare exit plan", None),
    ("LB", "Linda Brown", "0409 666 777", "CL-000131", "4309 8765 1234", "NDIS No.", "NDIS", "Active", "Meena George", "Sydney", "Annual plan review", None),
    ("TK", "Tom Kim", "0401 777 888", "CL-000132", "ACR11223344", "Aged Care ID", "Support at Home (SAH)", "Pending Onboarding", "James Wilson", "Perth", "Complete service agreement", ("orange", "Service agreement pending")),
]


def clients_list():
    actions = menu_btn("New Client", [("user-plus", "Convert a qualified enquiry", CV1), ("enquiry", "Start with a new enquiry", NEWENQ)],
                       kind="primary lg", icon="plus")
    head = page_head("Clients", "Manage active clients, onboarding, program status and next actions.", "users", actions)

    def up(v, c):
        return ' <span class="pill %s">↑ %s</span>' % (c, v)
    cards = scards(
        scard("users", "blue", "Total Clients", "142" + up("12%", "green"), "+15 this month"),
        scard("clock", "orange", "Pending Onboarding", "18" + up("0%", "orange"), "Needs completion"),
        scard("user", "green", "Active Clients", "96" + up("6%", "green"), "Receiving services"),
        scard("alert", "red", "Attention Required", "12" + up("20%", "red"), "Requires follow up"),
        scard("card", "purple", "Payment Setup Pending", "9" + up("13%", "purple"), "Awaiting payment details"))
    rows, hrefs = [], []
    for ini, name, phone, cid, pid, ptype, prog, status, cm, branch, nxt, flag in CLIENT_ROWS:
        mary = name == "Mary Smith"
        who = a(name, P["1"], "lnk b") if mary else '<b class="ink">%s</b>' % name
        fl = ('<span class="row" style="gap:6px"><span class="%s">%s</span><span class="small">%s</span></span>' % (flag[0], ic("alert-solid", style="width:20px;height:20px"), flag[1])) if flag else "–"
        rows.append(['<span class="row nowrap" style="gap:10px">%s<span>%s<small>%s</small></span></span>' % (av(ini, "slate"), who, phone),
                     '<span class="blue nowrap">%s</span>' % cid, "%s<small>(%s)</small>" % (pid, ptype), '<span class="blue">%s</span>' % prog,
                     st(status), cm, branch, nxt, fl, ic("more-v", "blue")])
        hrefs.append(P["1"] if mary else None)
    tbl = table(["Client", "Client ID", "Participant / Program ID", "Program", "Status", "Care Manager", "Branch", "Next Action", "Attention / Flags", ""],
                rows, "compact", hrefs=hrefs)
    find = card(None, '<div class="row">%s%s<span class="sp"></span>%s</div><div class="row wrap mt" style="align-items:flex-end">%s%s</div>' % (
        search_box("Search clients by name, client ID, participant/NDIS number, phone number or representative name...", "100%"),
        btn("Search", None, kind="primary", icon="search"), a("Clear filters", None, "lnk small"),
        "".join(fsel(l_, v, "165px" if l_ == "Care Manager" else "142px") for l_, v in [("Status", "All Statuses"), ("Program", "All Programs"), ("Branch", "All Branches"),
                                                     ("Care Manager", "All Care Managers"), ("Onboarding Stage", "All Stages"), ("Attention Flag", "All")]),
        btn("More Filters", None, icon="filter")))
    listing = card(None, tbl + cpager("Showing 1-10 of 142 clients", ("1", "2", "3", "4", "5", "…", "15"), "10", label=True, center=True), bcls="flush")
    attention = card("Needs Attention", "".join(
        '<a class="list-row" href="%s"><span class="%s">%s</span><div style="flex:1"><b class="small ink">%s</b><div class="xs muted">%s</div></div><span class="xs red">%s</span></a>' % (
            L(t), c, ic("alert-solid", style="width:24px;height:24px"), ti, who, w) for c, ti, who, w, t in [
            ("red", "Complete payment setup", "Mary Smith (%s)" % MARY_ENQ, "2 days ago", ENC + "7.3.html"),
            ("red", "Missing consent form", "Robert Johnson (CL-000126)", "3 days ago", None),
            ("orange", "Review representative authority", "Karen Ali (CL-000133)", "4 days ago", None),
            ("red", "Government verification pending", "Daniel Lee (CL-000128)", "5 days ago", None),
            ("orange", "Service agreement pending", "Tom Kim (CL-000132)", "5 days ago", None)]),
        icon="alert", color="red", acts=btn("View All", None, size="xs"), hcls="plain")
    upcoming = card("Upcoming Actions", "".join(
        '<a class="list-row" href="%s"><span class="datebox"><small>OCT</small><b>%s</b></span><div style="flex:1"><b class="small ink">%s</b><div class="xs muted">%s</div></div><span class="xs muted">%s</span></a>' % (
            L(t), d, ti, who, w) for d, ti, who, w, t in [
            ("16", "Complete client onboarding", "Mary Smith (%s)" % MARY_ENQ, "Today", ENC + "7.4.html"),
            ("17", "Follow up payment details", "Daniel Lee (CL-000128)", "Tomorrow", None),
            ("20", "Schedule service agreement", "John Davis (CL-000124)", "In 4 days", None),
            ("22", "Annual plan review", "Linda Brown (CL-000131)", "In 6 days", None),
            ("24", "Review care plan", "Sarah Patel (CL-000125)", "In 8 days", None)]),
        icon="calendar", acts=btn("View All", None, size="xs"), hcls="plain")
    info = callout("The Client &amp; Identity Backbone", "This client list is the core operational view for managing client information, onboarding, services, payments and ongoing care.")
    content = head + g("minmax(0,1fr) 310px", stack(cards, find, listing), stack(attention, upcoming, info))
    return app("Clients", content, "sd")


# ---------------------------------------------------------------------------
# Overview, Identity, Programs, Care Plan, Services
# ---------------------------------------------------------------------------
def overview():
    cards = scards(
        scard("user", "green", "Active Services", "3", "of 4 planned services", P["5"]),
        scard("calendar", "blue", "Next Appointment", "17 Oct 2024", "Home Care Visit<br>with Sarah Patel"),
        scard("dollar", "purple", "Outstanding Client Contribution", "$320", "from 1 invoice", P["9.3"]),
        scard("alert", "red", "Attention Required", '<span class="red">2 items</span>', "1 Finance · 1 Onboarding", P["7"]))
    pvb_left = '<div class="row top" style="gap:14px">%s<div><b class="ink">Planning vs Budget</b><div class="small blue">A snapshot of planned services and budget usage for the current period.</div></div></div>' % ib("calendar", "", "lg")
    pvb_right = (metrics([("Planned Services", "4", "in care plan"), ("Budget Available", "$12,000", "for current period"),
                          ("Planned Cost", "$8,400", "70% of budget"), ("Actual Used", "$4,320", "36% of budget"),
                          ("Remaining", '<span class="green">$7,680</span>', '<span class="green b">Within Budget</span>')]) +
                 '<div class="mt">%s</div><div class="row between xs mt-s"><span><b class="green">36%%</b> <span class="muted">used</span></span><span>$7,680 remaining</span></div>' % bar(36, "var(--green)"))
    pvb = card("Planning vs Budget", g("300px minmax(0,1fr)", pvb_left, pvb_right),
               acts=a("View Details " + ic("arrow-r"), P["6.5"], "lnk small b"), cls="tint", hcls="plain")
    claims = card("Claim Status", metrics([("Unclaimed", "$1,250", "3 services"), ("Submitted / Pending", "$680", "2 services"),
                                           ("Reconciled", '<span class="green">$4,320</span>', "12 services"), ("Variance", '<span class="green">$0</span>', "No issues")]),
                  acts=a("View Claims " + ic("arrow-r"), P["7.1"], "lnk small b"), hcls="plain")
    contrib = card("Client Contribution", metrics([("Calculated", "$480", "This period"), ("Invoiced", "$480", "1 invoice"),
                                                   ("Collected", '<span class="green">$160</span>', "To date"), ("Outstanding", '<span class="red">$320</span>', "1 invoice")]) +
                   '<div class="card tint mt"><div class="card-b g" style="--cols:1fr 1fr"><div class="row">%s<div><div class="small">Payment Method</div><b class="green">Direct Debit – Active</b></div></div><div class="row">%s<div><div class="small">Next Collection Date</div><b class="ink">28 Oct 2024</b></div></div></div></div>' % (
                       ic("card", "blue", "width:24px;height:24px"), ic("calendar", "blue", "width:24px;height:24px")),
                   acts=a("View Details " + ic("arrow-r"), P["9.1"], "lnk small b"), hcls="plain")
    recent = card("Recent Interactions", '<ul class="tl">%s</ul>' % "".join(
        '<li>%s<div><b class="blue">%s</b><small>%s</small><small>%s</small></div><span class="xs muted nowrap">%s</span></li>' % (ib(i, c), t, s, who, d)
        for i, c, t, s, who, d in [("phone", "", "Phone Call", "Discussed upcoming home care visit and transport support.", "John Smith", "14 Oct 2024"),
                                   ("home", "green", "Home Visit", "Completed routine home care visit. Client in good spirits.", "Sarah Patel", "10 Oct 2024"),
                                   ("file", "orange", "Care Plan Review", "Reviewed goals and discussed service adjustments.", "John Smith", "3 Oct 2024")]),
        acts=btn("View All", None, size="xs"), hcls="plain")
    notes = card("Internal Notes", "".join(
        '<div class="list-row">%s<div style="flex:1"><b class="blue small">%s</b><div class="small">%s</div><div class="row between xs muted mt-s"><span>%s</span><span>%s</span></div></div></div>' % (
            ib("file", "soft"), t, s, who, d) for t, s, who, d in [
            ("Client prefers morning appointments", "Mary is more comfortable with morning visits. Avoid scheduling afternoon appointments where possible.", "John Smith", "12 Oct 2024"),
            ("Discussed transport options", "Client is interested in community transport for social activities. Follow up in next care review.", "Sarah Patel", "8 Oct 2024")]),
        acts=btn("View All", P["11"], size="xs"), hcls="plain")
    reps = card("Representatives &amp; Consent",
                '<div class="row top" style="gap:14px">%s<div><b class="blue">Linda Brown</b><div class="small">Daughter (Primary Representative)</div><div class="small blue">0411 222 333</div><div class="small blue">linda.brown@email.com</div></div></div>'
                '<hr style="border:0;border-top:1px solid var(--line);margin:12px 0"><div class="small b">Consent Status</div><div class="row top mt-s">%s<div><b class="green">Consent Provided</b><div class="small">For service delivery, information sharing and billing.</div><div class="xs muted">Updated 4 Jan 2024</div></div></div>' % (
                    av("JB", "lg"), ib("check", "green", "lg")),
                acts=btn("View Details", P["10"], size="xs"), hcls="plain")
    body = cards + pvb + '<div class="mt"></div>' + g("1fr 1.25fr", claims, contrib) + '<div class="mt"></div>' + g("1fr 1fr 1fr", recent, notes, reps)
    return page("Overview", "Overview", body, "sd", "sd", timer=True)


def _edit(target=None):
    return btn("Edit", target, kind="soft", size="xs")


def _iv(value, icon):
    return '<span class="row between">%s<span class="ibtn">%s</span></span>' % (value, ic(icon))


def identity():
    personal = card("Personal Details", kv([("Full Name", "Mary Smith"), ("Preferred Name", "Mary"), ("Date of Birth", "14 Mar 1948 (76)"),
                                            ("Gender", "Female"), ("Primary Language", "English"), ("Cultural Background", "Not specified")], k="130px", cls="lines"),
                    icon="user", acts=_edit(), hcls="plain")
    photo = card("Profile Photo", '<div class="center">%s<div class="row mt" style="justify-content:center">%s%s</div></div>' % (
        '<span class="av" style="width:110px;height:110px;font-size:34px;background:#dfe5f0;color:var(--ink)">MS</span>',
        btn("Upload Photo", None), btn("Remove", None)), icon="user-solid", hcls="plain")
    status_ = card("Client Status", kv([("Status", st("Active")), ("Start Date", "01 Jan 2024"), ("End Date", "–"), ("Reason", "–")], k="110px", cls="lines"),
                   icon="users", acts=_edit(), hcls="plain")
    contact = card("Contact Information", kv([("Mobile", _iv("0412 345 678", "chat")), ("Home Phone", _iv("(07) 3123 4567", "phone")),
                                              ("Email", _iv("mary.smith@email.com", "mail")), ("Address", _iv("123 Main Street,<br>Sunnybank QLD 4109", "pin"))], k="110px", cls="lines"),
                   icon="phone", acts=_edit(), hcls="plain")
    emergency = card("Emergency Contact", kv([("Name", "John Smith (Son)"), ("Relationship", "Son"), ("Phone", _iv("0400 123 456", "phone")),
                                              ("Email", _iv("john.smith@email.com", "mail")), ("Address", '<span class="blue">Same as client</span>')], k="110px", cls="lines"),
                     icon="users", acts=pill("Primary Contact", "blue") + " " + _edit(P["10"]), hcls="plain")
    gp = card("GP / Health Information", kv([("GP Name", "Dr. Lisa Brown"), ("Clinic", "Sunnybank Medical Centre"), ("Phone", _iv("(07) 3344 5566", "phone")),
                                             ("Address", "456 Station Road,<br>Sunnybank QLD 4109")], k="100px", cls="lines") +
              '<div class="mt">%s</div>' % btn("View Health Information", None, icon_r="arrow-r", kind="soft block"),
              icon="plus-circle", acts=_edit(), hcls="plain")
    additional = card("Additional Information", kv([("Pension Status", "Age Pension"), ("Concession Card", "Yes (Commonwealth Seniors Health Card)"),
                                                    ("Veteran", "No"), ("CaLD", "No"), ("Preferred Contact Method", "Phone"),
                                                    ("Communication Notes", "Prefers morning calls.")], k="160px", cls="lines"),
                      icon="file", acts=_edit(), hcls="plain")
    important = card("Important Notes", '<div class="box-yellow">Client prefers female support workers.<br>Mobility issues – requires walker.<br>Lives with son.</div>',
                     icon="list", acts=_edit(P["11"]), hcls="plain")
    dates = card("Key Dates", kv([("Intake Date", "15 Dec 2023"), ("Service Start Date", "01 Jan 2024"), ("Next Review Date", "22 Oct 2026"),
                                  ("Care Plan Expiry", "30 Jun 2027"), ("Last Updated", "20 Sep 2026<br>by Sarah Lee")], k="130px", cls="lines"),
                 icon="calendar", acts=_edit(P["4"]), hcls="plain")
    body = g("1fr 1fr 1fr", personal, photo, status_) + '<div class="mt"></div>' + g("1fr 1fr 1fr", contact, emergency, gp) + \
        '<div class="mt"></div>' + g("1fr 1fr 1fr", additional, important, dates)
    return page("Identity", "Identity", body, "sd", "sd", timer=True)


def _program(icon, icolor, name, status, cols, m, sync):
    head = '<div class="prog-head"><span class="ib soft %s sq lg">%s</span><b class="ink" style="font-size:16px;min-width:230px">%s</b>%s%s<span class="sp"></span>%s</div>' % (
        icolor, ic(icon), name, st(status), "".join('<div class="col"><span>%s</span><b class="small">%s</b></div>' % c for c in cols), ic("chev-r", "blue"))
    total, spent, remaining, pct, pcolor, contrib, ccolor, eff, period = m
    money_ = ('<div class="prog-money"><div><span>Total Funding (Approved)</span><b>%s</b></div><div><span>Spent (Actual)</span><b>%s</b></div>'
              '<div><span>Remaining (Estimate)</span><b>%s</b></div><div><span>%% Used</span><div class="row"><b style="color:%s">%s%%</b>%s</div></div>'
              '<div><span>Client Contribution %s</span><b style="color:%s">%s</b> <span class="xs" style="display:inline">%s</span></div><div><span>Period</span><b style="font-size:13px;font-weight:500">%s</b></div></div>') % (
        total, spent, remaining, pcolor, pct, progress(min(pct, 100), pcolor), ic("info", "blue"), ccolor, contrib, eff, period)
    connected, sub, last_sync, updated = sync
    on = connected == "Connected"
    acts = (btn("Sync Now", None, icon="refresh", size="sm") + btn("View Integration", None, icon="file", size="sm")) if on else (
        '<span class="btn sm gray" style="opacity:.5">%s Sync Now</span><span class="btn sm gray" style="opacity:.5">%s View Integration</span>' % (ic("refresh"), ic("file")))
    status_line = ('<span class="row xs green">%s All data up to date</span>' % ic("check-circle")) if on else (
        '<span class="row xs muted">%s Manual data entry only</span>' % ic("info"))
    sync_ = ('<div class="prog-sync">%s<div><b class="small">Services Australia (Aged Care API)</b> %s<div class="xs muted mt-s">%s</div></div>'
             '<div class="col"><span>Last Sync</span><b>%s</b></div><div class="col"><span>Last Updated</span><b>%s</b></div><span class="sp"></span>'
             '<div class="right"><div class="row">%s</div><div class="mt-s">%s</div></div></div>') % (
        ic("shield", "blue", "width:30px;height:30px"), st(connected, ""), sub, last_sync, updated, acts, status_line)
    return '<div class="prog-block">%s%s%s</div>' % (head, money_, sync_)


def programs():
    blocks = [
        _program("home", "red", "Support at Home (SAH)", "Active",
                 [("Start Date", "01 Jan 2024"), ("End Date", "–"), ("Care Manager", "John Smith"), ("Funding Level", "Level 4"), ("Service Region", "Sydney, NSW")],
                 ("$24,000", "$11,420", "$12,580", 48, "var(--green)", "17.5%", "var(--red)", "Effective 01 Jul 2026", "1 Jan 2024 – 30 Jun 2027"),
                 ("Connected", 'Client Match: <b class="green">Verified</b> &nbsp; Funding Sync: <b class="green">Current</b>', "20 Sep 2026 02:14 AM", "20 Sep 2026 01:48 AM")),
        _program("user-solid", "purple", "Home Care Package (HCP)", "Inactive",
                 [("Start Date", "–"), ("End Date", "31 Dec 2023"), ("Care Manager", "Jane Roberts"), ("Funding Level", "Level 2"), ("Service Region", "Sydney, NSW")],
                 ("$18,000", "$17,850", "$150", 99, "var(--red)", "19.74%", "var(--red)", "Effective 01 Jan 2026", "1 Jan 2024 – 31 Dec 2023"),
                 ("Connected", 'Client Match: <b class="green">Verified</b> &nbsp; Funding Sync: <b class="green">Current</b>', "19 Sep 2026 02:10 AM", "19 Sep 2026 02:08 AM")),
        _program("heart", "orange", "Commonwealth Home Support Program (CHSP)", "Ended",
                 [("Start Date", "01 Jul 2021"), ("End Date", "31 Dec 2022"), ("Care Manager", "Unassigned"), ("Funding Level", "Standard"), ("Service Region", "Sydney, NSW")],
                 ("$5,000", "$5,000", "$0", 100, "var(--red)", "0%", "var(--green)", "Effective 01 Jul 2021", "1 Jul 2021 – 31 Dec 2022"),
                 ("Not Applicable", "CHSP data not available via API.", "–", "–")),
    ]
    body = card("Programs", "".join(blocks), acts=btn("Add Program", None, icon="plus"), hcls="plain")
    return page("Programs", "Programs", body, "sd", "sd", timer=True)


def care_plan():
    plan = card("Care Plan", kv([("Care Plan Name", "Mary Smith Care Plan 2024"), ("Program", "Support at Home (SAH)"), ("Start Date", "01 Jan 2024"),
                                 ("Review Date", "22 Oct 2026"), ("Care Manager", "John Smith"), ("Plan Status", "Current"), ("Version", "V2 (01 Jan 2025)"),
                                 ("Prepared By", "John Smith"), ("Approved By", "Mary Smith (Client)"), ("Approved Date", "05 Jan 2025"),
                                 ("Client Involvement", "Yes (with representative)"), ("Representative", "Daughter - Sarah Smith"),
                                 ("Last Updated", "15 Sep 2026 by John Smith")], k="140px", cls="lines blue"),
                icon="file", color="purple", acts=st("Current") + " " + _edit(), hcls="plain")
    goals = card("Care Goals", "".join(
        '<div class="goal %s"><div class="row top">%s<div><b>%s</b><span class="muted">%s</span></div></div><div class="row between xs mt-s"><span>Progress: <b class="%s" style="display:inline;font-size:11px">%s</b></span><span>Review: 22 Oct 2026</span><span>Owner: John Smith</span></div></div>' % (
            c, ic(i, t, "width:26px;height:26px"), ti, s, pc, p) for c, i, t, ti, s, pc, p in [
            ("blue", "home", "blue", "Maintain independence at home", "Remain living safely and comfortably in own home.", "green", "On Track"),
            ("green", "heart", "green", "Improve mobility and physical wellbeing", "Maintain mobility and reduce risk of falls.", "green", "On Track"),
            ("purple", "users", "t-purple", "Maintain social connection", "Continue community and family engagement.", "red", "Needs Review")]) +
        '<div class="center">%s</div>' % a("View All Goals " + ic("arrow-r"), None, "lnk small b"),
        icon="target", color="green", acts=_edit(), hcls="plain")
    prefs = card("Client Preferences", kv([("Preferred Language", "English"), ("Cultural Background", "Australian"), ("Communication Method", "Phone, Email"),
                                           ("Preferred Contact Time", "Morning"), ("Gender Preference (Workers)", "Female"),
                                           ("Other Preferences", "Prefers consistent workers.<br>Prefers morning appointments.<br>Prefers same worker for personal care.<br>Values independence and privacy.")],
                                          k="170px", cls="lines blue"), icon="user", acts=_edit(), hcls="plain")
    svc = table(["Service Category", "Service Name", "Frequency", "Duration", "Start Date", "End Date", "Status", "Actions"], [
        ['<span class="blue">%s</span>' % r[0], '<span class="blue">%s</span>' % r[1], r[2], r[3], r[4], r[5], st(r[6]), ic("more-v", "blue")] for r in [
            ("Personal Care", "Personal Care", "2 x week", "1 hour", "01 Jan 2024", "-", "Active"),
            ("Domestic Assistance", "Domestic Assistance", "1 x week", "2 hours", "01 Jan 2024", "-", "Active"),
            ("Transport", "Community Access / Transport", "Fortnightly", "1 hour", "01 Jan 2024", "-", "Active"),
            ("Allied Health", "Physiotherapy", "1 x month", "1 hour", "01 Feb 2024", "-", "Active"),
            ("Equipment &amp; AT HM", "Home Modifications", "One-off", "-", "10 Mar 2024", "10 Mar 2024", "Completed")]], "compact", hrefs=[P["5"]] * 5)
    planned = card("Planned Services (from Estimate)",
                   '<div class="callout row">%s<div style="flex:1">Planned services are created from the accepted estimate and managed in the <strong class="ink">Services</strong> tab.<br>You can view a summary here. To add, modify or end services, go to Services.</div>%s</div>' % (
                       ic("info"), btn("View Services", P["5"], icon_r="arrow-r")) + svc +
                   '<div class="center mt-s">%s</div>' % a("View All Services " + ic("arrow-r"), P["5"], "lnk small b"),
                   icon="grid", color="purple", hcls="plain")
    risk = card("Risk &amp; Support Needs", kv([("Primary Risks", "Fall risk, reduced mobility, medication management"),
                                                ("Support Needs", "Assistance with personal care, household tasks and transport."),
                                                ("Environmental Factors", "Lives in single-level home. Steps at front entrance."),
                                                ("Other Considerations", "Requires walker for mobility. Prefers morning appointments.")], k="150px", cls="lines blue"),
                icon="warn", color="red", acts=_edit(), hcls="plain")
    notes = card("Care Plan Notes", '<div class="box-yellow">Client prefers morning appointments and consistent female support workers. Focus on maintaining independence and social connection. '
                 'Monitor mobility and review plan at next scheduled review on 22 Oct 2026. Notify care team if there is a change in health condition, hospitalisation or significant change in support needs. '
                 'Refer to Services tab for detailed service information and delivery schedule.</div>', icon="file", acts=_edit(P["11"]), hcls="plain")
    review = card("Plan Review &amp; Triggers", kv([("Next Review Date", "22 Oct 2026"),
                                                   ("Review Triggers", '<ul class="small" style="margin:0;padding-left:16px;color:var(--ink)"><li>Significant change in health condition</li><li>Hospitalisation</li><li>Major service change</li><li>Funding change</li><li>Client or representative request</li></ul>'),
                                                   ("Version History", a("View Plan History " + ic("arrow-r"), None, "lnk b"))], k="130px"),
                  icon="calendar", acts=_edit(), hcls="plain")
    body = g("1fr 1fr 1fr", plan, goals, prefs) + '<div class="mt"></div>' + planned + '<div class="mt"></div>' + g("1fr 1fr 1fr", risk, notes, review)
    return page("Care Plan", "Care Plan", body, "sd", "sd", timer=True)


def services():
    cards = scards(
        scard("users", "blue", "Active Services", "4", "Services currently in delivery"),
        scard("calendar", "blue", "Upcoming Services This Week", "6 visits", "Scheduled services in the next 7 days"),
        scard("pie", "blue", "Service Status", '<span class="green">3</span> <small style="font-size:13px">active</small> <span class="blue">1</span> <small style="font-size:13px">completed</small> <span class="orange">0</span> <small style="font-size:13px">on hold</small>', "Across all services"),
        scard("check-circle", "green", "Budget Check", '<span class="green">Within Budget</span>', "Planned services aligned with funding", P["6.5"]))
    worker = {"Sarah Patel": P["13"], "Linda Brown": P["13"], "John Smith": P["13"], "Move Well Physio": M2_CA}
    rows = [("Personal Care", "Morning Personal Care", "2 x week", "1 hour", "Sarah Patel", "SAH-SERV0010", "01 Jan 2024", "Active"),
            ("Domestic Assistance", "Home Cleaning", "1 x week", "2 hours", "Linda Brown", "SAH-SERV0012", "01 Jan 2024", "Active"),
            ("Transport", "Community Access / Transport", "Fortnightly", "1 hour", "John Smith", "SAH-SERV0016", "01 Jan 2024", "Active"),
            ("Allied Health", "Physiotherapy", "1 x month", "1 hour", "Move Well Physio", "SAH-SERV0045", "01 Feb 2024", "Active"),
            ("Equipment &amp; AT HM", "Home Modifications", "One-off", "-", None, "SAH-ATHM0102", "10 Mar 2024", "Completed")]
    tbl = table(["Service Category", "Service Name", "Frequency", "Duration", "Provider / Worker", "Service Code", "Start Date", "Status", "Actions"], [
        ['<span class="blue">%s</span>' % r[0], '<span class="blue">%s</span>' % r[1], r[2], r[3],
         a(r[4], worker[r[4]], "lnk u") if r[4] else "Supplier Pending", r[5], r[6], st(r[7]), ic("more-v", "blue")] for r in rows], "compact")
    records = card("Service Records",
                   '<div class="callout">%s<div>Services were initially populated from the accepted estimate and can now be managed here.<br>Budget effects for services are checked in %s.</div></div>' % (
                       ic("info"), a("<strong>Funding &amp; Budgets</strong>", P["6.1"], "lnk")) + tbl + cpager("Showing 1 to 5 of 5 services"),
                   icon="grid", acts=search_box("Search services...", "220px") + btn("Filter", None, icon="filter") + btn("Add Service", None, kind="primary", icon="plus"),
                   hcls="plain")
    upcoming = card("Upcoming Services", table(["Date &amp; Time", "Service Name", "Provider / Worker"], [
        ['<span class="blue">%s</span>' % d, s, w] for d, s, w in [("17 Oct 2024, 8:00 AM", "Personal Care", "Sarah Patel"), ("18 Oct 2024, 10:00 AM", "Domestic Assistance", "Linda Brown"),
                                                                    ("21 Oct 2024, 2:00 PM", "Physiotherapy", "Move Well Physio"), ("23 Oct 2024, 9:00 AM", "Community Access", "John Smith"),
                                                                    ("25 Oct 2024, 11:00 AM", "Personal Care", "Sarah Patel")]], "compact"),
                    icon="calendar", acts=btn("View Schedule", None, icon_r="arrow-r", size="xs"), hcls="plain", bcls="flush")
    notes = card("Service Notes", '<div class="box-yellow"><ul><li>Client prefers morning personal care visits.</li><li>Transport to medical appointments should be prioritised.</li>'
                 '<li>Physiotherapy provider to send monthly progress update.</li><li>Home modifications to be coordinated once supplier is confirmed.</li>'
                 '<li>Notify client in advance of any changes to regular service times.</li></ul></div>', icon="file", acts=_edit(), hcls="plain")
    cats = card("Service Categories", "".join('<div class="row" style="padding:6px 0;border-bottom:1px solid var(--line-soft)"><span class="blue small">%s</span><span class="sp"></span><span class="pill blue round">1</span></div>' % c
                                              for c in ["Personal Care", "Domestic Assistance", "Transport", "Allied Health", "Equipment &amp; AT HM"]), icon="grid", hcls="plain")
    body = cards + records + '<div class="mt"></div>' + g("1fr 1fr 1fr", upcoming, notes, cats)
    return page("Services", "Services", body, "sd", "sd", timer=True)


# ---------------------------------------------------------------------------
# Funding & Budgets
# ---------------------------------------------------------------------------
USAGE_ROWS = [("Personal Care", 40, "#2563eb", "$3,200 / $8,000", "40%"), ("Domestic Assistance", 20, "#16a34a", "$1,200 / $6,000", "20%"),
              ("Transport", 20, "#f97316", "$600 / $3,000", "20%"), ("Allied Health", 26, "#7c3aed", "$1,800 / $7,000", "26%"),
              ("Social Support", 15, "#ef4444", "$600 / $4,000", "15%"), ("Equipment &amp; AT / HM", 20, "#94a3b8", "$1,020 / $5,000", "20%")]
USAGE_LEGEND = '<div class="row xs mt" style="justify-content:center;gap:16px"><span class="row"><span class="dot" style="background:#2563eb"></span>Actual Used</span><span class="row"><span class="dot" style="background:#e5e9f2"></span>Remaining</span></div>'


def kv_link(label, value, target, icon):
    return (label, '<span class="row">%s%s</span>' % (ic(icon, "blue"), a(value, target, "lnk u")))


def funding_overview():
    cards = scards(scard("file", "blue", "Total Approved Funding", "$45,000.00", "For current period"),
                   scard("card", "green", "Available Funding", "$31,740.00", "70.5% of approved"),
                   scard("calendar", "orange", "Planned Spend", "$13,260.00", "29.5% of approved", P["6.2"]),
                   scard("bars", "purple", "Actual Used", "$8,420.00", "18.7% of approved", P["6.5"]),
                   scard("pie", "green", "Remaining Balance", '<span class="green">$23,320.00</span>', '<span class="green">51.8% of approved</span>'))
    profile = card("Current Funding Profile", kv_cols([
        ("Program", '<span class="ink">Support at Home (SAH)</span>'), ("Classification / Funding Level", '<span class="ink">Level 4</span>'), ("Funding Status", st("Active", "")),
        ("Current Period", '<span class="ink">1 Oct 2026 – 31 Dec 2026</span>'), ("Start Date", '<span class="ink">1 Jul 2026</span>'), ("Review Date", '<span class="ink">15 Dec 2026</span>'),
        ("Primary Funding Source", '<span class="ink">Services Australia</span>'), ("Services Australia Sync", '<span class="green">%s Current / Connected</span>' % ic("check-circle")),
        ("Last Sync", '<span class="ink">30 Sep 2026 9:42am</span>')], n=3) +
        '<div class="b ink mt">Client Contribution Benchmark %s</div>' % ic("info", "blue") +
        table(["Category", "Benchmark Contribution"], [["Independence", "17.5%"], ["Clinical", "0%"], ["Daily Living", "25.0%"]], "compact") +
        '<div class="xs muted mt-s">%s Contribution percentages are based on aged care benchmark assessment.</div>' % ic("info"),
        icon="file", hcls="plain")
    snapshot = card("Funding Usage Snapshot", usage(USAGE_ROWS) + USAGE_LEGEND, icon="bars", color="purple", hcls="plain")
    by_cat = card("Funding by Service Category", table(["Service Category", "Budget Allocated", "Planned", "Actual Used", "Remaining", "Status"], [
        [c, b_, p, u, r, st(s)] for c, b_, p, u, r, s in [
            ("Personal Care", "$8,000.00", "$3,600.00", "$3,200.00", "$4,800.00", "On Track"), ("Domestic Assistance", "$6,000.00", "$2,400.00", "$1,200.00", "$4,800.00", "On Track"),
            ("Transport", "$3,000.00", "$1,200.00", "$600.00", "$2,400.00", "On Track"), ("Allied Health", "$7,000.00", "$3,600.00", "$1,800.00", "$5,200.00", "On Track"),
            ("Social Support", "$4,000.00", "$1,800.00", "$600.00", "$3,400.00", "On Track"), ("Equipment &amp; AT / HM", "$5,000.00", "$600.00", "$1,020.00", "$3,980.00", "Watch")]],
        "compact", foot=["Total", "$33,000.00", "$13,200.00", "$8,420.00", "$24,580.00", ""]), icon="grid", hcls="plain", bcls="flush")
    keys = card("Key Dates &amp; Controls", kv([
        ("Next Funding Review", '<span class="row">%s 15 Dec 2026</span>' % ic("calendar", "blue")),
        kv_link("Statement Cycle", "Quarterly (1 Oct 2026 – 31 Dec 2026)", P["14"], "calendar"),
        kv_link("Estimate Linked", "EST-2026-001", P["6.3"], "file"),
        kv_link("Funding Plan Linked", "FP-2026-0021", P["6.4"], "file"),
        ("Alerts", pill("No critical issues", "green", "check-circle", "round"))], k="150px", cls="lines blue"), icon="calendar", hcls="plain")
    moves = card("Funding Movements", table(["Date", "Type", "Reference", "Amount", "Effect on Balance"], [
        [d, t, a(r, tg, "lnk"), amt, money(eff)] for d, t, r, tg, amt, eff in [
            ("1 Jul 2026", "Opening Balance", "OB-2026-001", None, "$0.00", "$0.00"),
            ("1 Jul 2026", "Rollover Applied", "ROL-2026-001", None, "$5,000.00", "+ $5,000.00"),
            ("15 Sep 2026", "Estimate Approved", "EST-2026-001", P["6.3"], "$13,260.00", "- $13,260.00"),
            ("16 Sep 2026", "Services Delivered", "SV-2026-0045", P["5"], "$8,420.00", "- $8,420.00"),
            ("25 Sep 2026", "Adjustment Received", "ADJ-2026-002", P["7.2"], "$500.00", "+ $500.00")]], "compact"),
        icon="refresh", hcls="plain", bcls="flush")
    body = fund_tabs("Funding Overview") + cards + g("1.5fr 1fr", stack(profile, by_cat, moves), stack(snapshot, keys))
    return page("Funding Overview", "Funding & Budgets", body, "fund")


def budget_plan():
    cards = scards(scard("file", "blue", "Total Budget Allocated", "$33,000.00", "For current period"),
                   scard("card", "green", "Planned Cost", "$24,580.00", "74.5% of total budget"),
                   scard("box", "orange", "Committed / Reserved", "$4,200.00", "12.7% of total budget", P["6.2.1"]),
                   scard("bars", "purple", "Actual Used", "$8,420.00", "25.5% of total budget"),
                   scard("pie", "green", "Remaining Budget", '<span class="green">$24,580.00</span>', '<span class="green">74.5% remaining</span>'))
    by_cat = card("Budget Plan by Service Category", table(
        ["Service Category", "Budget Allocated", "Planned Units", "Unit Rate", "Planned Cost", "Actual Used", "Remaining", "Status"], [
            [c, b_, u, r, p, au, rem, st(s)] for c, b_, u, r, p, au, rem, s in [
                ("Personal Care", "$8,000.00", "160 hrs", "$40.00", "$6,400.00", "$3,200.00", "$4,800.00", "On Track"),
                ("Domestic Assistance", "$6,000.00", "120 hrs", "$20.00", "$2,400.00", "$1,200.00", "$4,800.00", "On Track"),
                ("Transport", "$3,000.00", "60 trips", "$20.00", "$1,200.00", "$600.00", "$2,400.00", "On Track"),
                ("Allied Health", "$7,000.00", "24 hrs", "$150.00", "$3,600.00", "$1,800.00", "$5,200.00", "On Track"),
                ("Social Support", "$4,000.00", "30 hrs", "$60.00", "$1,800.00", "$600.00", "$3,400.00", "On Track"),
                ("Equipment &amp; AT / HM", "$5,000.00", "10 items", "$500.00", "$5,000.00", "$1,020.00", "$3,980.00", "Watch")]],
        "compact", foot=["Total", "$33,000.00", "-", "-", "$24,580.00", "$8,420.00", "$24,580.00", "-"]), icon="file", hcls="plain", bcls="flush")
    alloc = card("Budget Allocation vs Actual Used", usage(USAGE_ROWS, "140px") + USAGE_LEGEND, icon="bars", hcls="plain")
    lines = [("Personal Care", "Personal Care (Home)", "Weekly", "1.0 hr", "52 hrs", "$2,080.00", "EST-2026-001", "On Track"),
             ("Personal Care", "Shower Assistance", "Weekly", "1.5 hrs", "52 hrs", "$3,120.00", "EST-2026-001", "On Track"),
             ("Domestic Assistance", "Household Cleaning", "Weekly", "2.0 hrs", "52 hrs", "$2,080.00", "EST-2026-002", "On Track"),
             ("Transport", "Community Access", "Weekly", "1 trip", "52 trips", "$1,040.00", "EST-2026-003", "On Track"),
             ("Allied Health", "Physiotherapy", "Fortnightly", "1.0 hr", "24 hrs", "$3,600.00", "EST-2026-004", "On Track"),
             ("Social Support", "Social Support Group", "Weekly", "2.0 hrs", "30 hrs", "$1,800.00", "EST-2026-005", "On Track"),
             ("Equipment &amp; AT / HM", "Shower Chair", "One-off", "1 item", "1 item", "$800.00", "EST-2026-006", "On Track"),
             ("Equipment &amp; AT / HM", "Grab Rails Installation", "One-off", "1 item", "1 item", "$1,200.00", "EST-2026-006", "Watch"),
             ("Equipment &amp; AT / HM", "Bed Rail", "One-off", "1 item", "1 item", "$3,000.00", "EST-2026-006", "On Track")]
    planned = card("Planned Services &amp; Budget Lines", table(
        ["#", "Service Category", "Service Name", "Frequency", "Duration", "Planned Units", "Planned Cost", "Linked Estimate", "Status"],
        [[str(i)] + list(r[:6]) + [a(r[6], P["6.3"], "lnk u"), st(r[7])] for i, r in enumerate(lines, 1)], "compact tight",
        foot=["", "<b>Total Planned Cost</b>", "", "", "", "", "$24,580.00", "", ""]), icon="list", hcls="plain", bcls="flush")
    controls = card("Budget Controls &amp; Alerts", kv([
        kv_link("Linked Estimate", "EST-2026-001", P["6.3"], "file"), kv_link("Linked Funding Plan", "FP-2026-0021", P["6.4"], "file"),
        ("Budget Period", '<span class="row">%s 1 Oct 2026 – 31 Dec 2026</span>' % ic("calendar", "blue")),
        ("Next Budget Review", '<span class="row">%s 15 Dec 2026</span>' % ic("calendar", "blue")),
        ("Review Frequency", '<span class="row">%s Quarterly</span>' % ic("user", "blue")),
        ("Approval Status", pill("Approved", "green", "check-circle", "round")), ("Budget Status", pill("Within Budget", "green", "check-circle", "round")),
        ("Alerts", pill("No critical issues", "green", "check-circle", "round"))], k="150px", cls="lines blue"), icon="calendar", hcls="plain")
    body = fund_tabs("Budget Plan") + cards + g("1.85fr 1fr", by_cat, alloc) + '<div class="mt"></div>' + g("1.85fr 1fr", planned, controls)
    return page("Budget Plan", "Funding & Budgets", body, "fund")


def fund_reservations():
    cards = scards(scard("file", "blue", "Total Budget Allocated", "$33,000.00", "For current period"),
                   scard("card", "green", "Planned Budget", "$24,580.00", "74.5% of total budget", P["6.2"]),
                   scard("box", "orange", "Reserved / Committed Funds", "$4,200.00", "12.7% of total budget"),
                   scard("bars", "purple", "Actual Used", "$8,420.00", "25.5% of total budget"),
                   scard("pie", "green", "Available to Reserve", '<span class="green">$20,380.00</span>', "61.8% of total budget"))
    res = [("RES-2026-001", "Clean &amp; Co", "Domestic Assistance", "Household Cleaning", "PO-4501", "1 Oct 2026 –<br>31 Dec 2026", "$2,400.00", "$0.00", "$2,400.00", "Reserved"),
           ("RES-2026-002", "Move Well Physio", "Allied Health", "Physiotherapy", "QUOTE-7783", "1 Oct 2026 –<br>31 Dec 2026", "$1,800.00", "$600.00", "$1,200.00", "Partially Invoiced"),
           ("RES-2026-003", "Bright Health Pty Ltd", "Personal Care", "Personal Care (Home)", "PO-4510", "1 Oct 2026 –<br>31 Dec 2026", "$2,000.00", "$2,000.00", "$0.00", "Fully Used"),
           ("RES-2026-004", "Transit Solutions", "Transport", "Community Access", "QUOTE-7821", "1 Nov 2026 –<br>31 Jan 2027", "$1,200.00", "$0.00", "$1,200.00", "Reserved"),
           ("RES-2026-005", "Clean &amp; Co", "Equipment &amp; AT / HM", "Shower Chair", "PO-4515", "1 Oct 2026 –<br>31 Dec 2026", "$800.00", "$0.00", "$800.00", "Released")]
    reservations = card("Supplier Fund Reservations", table(
        ["Reservation ID", "Supplier / Provider", "Service Category", "Service Name", "Linked Quote / PO", "Reservation Period", "Reserved Amount", "Invoiced Against Reserve", "Remaining Reserved", "Status", "Actions"],
        [[a(r[0], None, "lnk u"), r[1], r[2], r[3], a(r[4], P["8"], "lnk u"), r[5], r[6], r[7], r[8], st(r[9]), ic("more-v", "blue")] for r in res], "compact wrap"),
        icon="list", acts=btn("Reserve Funds", None, kind="primary", icon="plus", size="sm") + btn("", None, icon="more-v", size="sm"), hcls="plain", bcls="flush")
    logic = card("Reservation Logic", num_steps([
        ("#e5ecfb;color:var(--ink)", "Supplier submits quote or purchase order", "Supplier provides a quote or purchase order for agreed services or supports."),
        ("#e5ecfb;color:var(--ink)", "Staff reserve budget", "Reserve budget against the correct service category and funding period."),
        ("#e5ecfb;color:var(--ink)", "Reduced available budget", "Reserved funds reduce the available to reserve budget but do not increase actual used yet."),
        ("#e5ecfb;color:var(--ink)", "Convert to actual when invoiced", "When the supplier invoice arrives, the reserved funds convert to invoiced / actual spend."),
        ("#e5ecfb;color:var(--ink)", "Release if unused", "If the service is not used or the purchase does not proceed, the reservation can be released back to the available budget.")]),
        icon="info", hcls="plain")
    linked = card("Linked Estimates &amp; Funding Plans", table(
        ["#", "Reservation ID", "Linked Estimate", "Linked Funding Plan", "Service Category", "Service Name", "Estimated Amount", "Reserved Amount", "Status"], [
            [str(i), a(r, None, "lnk u"), a(e, P["6.3"], "lnk u"), a("FP-2026-0021", P["6.4"], "lnk u"), c, s, ea, ra,
             pill(stt, "green" if stt == "Active" else "gray", "check-circle", "round")] for i, (r, e, c, s, ea, ra, stt) in enumerate([
                ("RES-2026-001", "EST-2026-001", "Domestic Assistance", "Household Cleaning", "$2,400.00", "$2,400.00", "Active"),
                ("RES-2026-002", "EST-2026-002", "Allied Health", "Physiotherapy", "$3,600.00", "$1,800.00", "Active"),
                ("RES-2026-003", "EST-2026-003", "Personal Care", "Personal Care (Home)", "$2,000.00", "$2,000.00", "Active"),
                ("RES-2026-004", "EST-2026-004", "Transport", "Community Access", "$1,200.00", "$1,200.00", "Active"),
                ("RES-2026-005", "EST-2026-005", "Equipment &amp; AT / HM", "Shower Chair", "$800.00", "$800.00", "Released")], 1)], "compact tight"),
        icon="link", hcls="plain", bcls="flush")
    impact = card("Budget Impact", usage([("Budget Allocated", 100, "#2563eb", "$33,000.00", ""), ("Planned Budget", 74.5, "#60a5fa", "$24,580.00", "74.5%"),
                                          ("Reserved / Committed", 12.7, "#f97316", "$4,200.00", "12.7%"), ("Actual Used", 25.5, "#7c3aed", "$8,420.00", "25.5%"),
                                          ("Remaining Available", 61.8, "#16a34a", "$20,380.00", "61.8%")], "140px") +
                  '<div class="mt">%s</div>' % callout("", "Reserved / Committed reduces the available to reserve budget but is not counted as actual used until an invoice is received."),
                  icon="calendar", hcls="plain")
    body = fund_tabs("Budget Plan") + cards + g("2.7fr 1fr", reservations, logic) + '<div class="mt"></div>' + g("2.7fr 1fr", linked, impact)
    return page("Budget Plan — Fund Reservations", "Funding & Budgets", body, "fund")


def estimates():
    head = ('<div class="banner">%s<div><h2>Funding &amp; Budgets</h2><p>View funding, budgets, estimates, funding plans and actual vs plan for this client.</p></div><div class="acts">%s</div></div>' % (
        ib("dollar", "green", "lg"), btn("New Estimate", ENE + "1.html", kind="primary lg", icon="plus")))
    cards = scards(scard("file", "blue", "Total Estimates", "3", "All time"), scard("check-circle", "green", "Executed Estimates", "1", "33.3%"),
                   scard("clock", "orange", "Draft Estimates", "1", "33.3%"), scard("x-circle", "purple", "Cancelled / Superseded", "1", "33.3%"))
    rows = [("EST-2026-001", "Support at Home (SAH)", "1 Oct 2026 – 31 Dec 2026", "15 Sep 2026", "Executed", "$13,260.00", "$9,800.00", "$3,460.00", "FP-2026-0021"),
            ("EST-2026-002", "Support at Home (SAH)", "1 Jan 2027 – 31 Mar 2027", "20 Sep 2026", "Draft", "$11,500.00", "$8,200.00", "$3,300.00", "-"),
            ("EST-2026-003", "Private Services", "1 Oct 2026 – 31 Dec 2026", "10 Sep 2026", "Cancelled", "$4,800.00", "$0.00", "$4,800.00", "-")]
    tbl = table(["Estimate No.", "Program", "Period", "Created Date", "Status", "Total (Inc. GST)", "Funding Amount", "Client Contribution", "Linked Funding Plan", "Actions"], [
        ['<span class="blue">%s</span>' % r[0], '<span class="blue">%s</span>' % r[1], '<span class="blue">%s</span>' % r[2], r[3], st(r[4]), "<b>%s</b>" % r[5], r[6],
         '<span class="orange">%s</span>' % r[7], a(r[8], P["6.4"], "lnk") if r[8] != "-" else "-", ic("more-v", "blue")] for r in rows],
        "compact", hrefs=[None, ENE + "3.html", None], check=True, sel=0)
    est_list = card("Estimates (3)", tbl + cpager("Showing 1 – 3 of 3 estimates", rows="10"), hcls="plain", bcls="flush")
    detail_head = '<div class="row" style="gap:14px">%s<div><div class="row"><b class="ink" style="font-size:20px">EST-2026-001</b>%s</div><div class="small blue">1 Oct 2026 – 31 Dec 2026 &nbsp;|&nbsp; Created: 15 Sep 2026 &nbsp;|&nbsp; Approved: 20 Sep 2026</div></div><span class="sp"></span>%s%s%s%s</div>' % (
        ib("file", "", "lg"), st("Executed", ""), btn("View Estimate (PDF)", None, icon="file-pdf", size="sm"), btn("View Funding Plan", P["6.4"], icon="grid", size="sm"),
        btn("View Services", P["5"], icon="list", size="sm"), btn("", None, icon="more-v", size="sm"))
    details = card("Estimate Details", kv([("Estimate No.", "EST-2026-001"), ("Program", "Support at Home (SAH)"), ("Period", "1 Oct 2026 – 31 Dec 2026"),
                                           ("Created Date", "15 Sep 2026"), ("Approved Date", "20 Sep 2026"), ("Effective From", "1 Oct 2026"), ("Status", st("Executed", "")),
                                           ("Created From", a("NQ-2026-005", CV1, "lnk u"))], k="110px", cls="blue"), hcls="plain", cls="tint")
    fin = stack(card("Financial Summary (Inc. GST)", kv([("Total Estimate", "<b>$13,260.00</b>"), ("Funding Amount", "<b>$9,800.00</b>"), ("Client Contribution", "<b>$3,460.00</b>"),
                                                         ("Forecast Balance", '<b class="hl">$31,740.00</b>')], k="170px", cls="lines"), hcls="plain", cls="tint"),
                card("Converted To", kv([("Funding Plan", a("FP-2026-0021 " + ic("ext"), P["6.4"], "lnk u")),
                                         ("Service Agreement", a("SA-2026-0045 " + ic("ext"), M2_DASH, "lnk u"))], k="170px"), hcls="plain", cls="tint"))
    rel = stack(card("Related Records", kv([("Enquiry", a(MARY_ENQ + " " + ic("ext"), CV1, "lnk u")), ("Funding Plan", a("FP-2026-0021 " + ic("ext"), P["6.4"], "lnk u")),
                                            ("Service Agreement", a("SA-2026-0045 " + ic("ext"), M2_DASH, "lnk u")), ("Services Created", a("6 services", P["5"], "lnk"))], k="140px"), hcls="plain", cls="tint"),
                card("Documents", "".join('<div class="row" style="padding:5px 0"><span class="blue small">%s</span><span class="sp"></span><span class="small">20 Sep 2026</span>%s</div>' % (d, ic("download", "blue"))
                                          for d in ["Estimate Snapshot (PDF)", "Estimate Lines (Excel)"]), hcls="plain", cls="tint"))
    detail = '<section class="card" style="border-left:3px solid var(--primary)"><div class="card-b">%s<div class="mt">%s</div></div></section>' % (
        detail_head, g("1fr 1fr 1fr", details, fin, rel))
    rel_rows = [("ABC Brokerage Pty Ltd", M2_PS, "Broker / Intermediary", ["Referrer", "Client Manager"], "1 Jul 2026", "Linda Brown"),
                ("Bright Health Pty Ltd", M2_CA, "Organisation / Supplier", ["Service Provider"], "1 Aug 2026", "Mark Taylor"),
                ("Move Well Physio", M2_CA, "Organisation / Supplier", ["Service Provider"], "15 Aug 2026", "Sarah Lee")]
    rel_tbl = table(["Organisation / Person", "Type", "Relationship Role", "Start Date", "Status", "Primary Contact", "Actions"], [
        [a(n + " " + ic("ext"), t, "lnk u"), ty, " ".join(pill(r, "blue") for r in roles), sd_, st("Active"), pc, ic("more-v", "blue")]
        for n, t, ty, roles, sd_, pc in rel_rows], "compact tight", sel=0)
    rel_detail = card("Relationship Details", g("1fr 1.3fr", '<div><b class="ink" style="font-size:16px">ABC Brokerage Pty Ltd</b><div class="blue small">Broker / Intermediary</div><div class="mt-s">%s</div></div>' % st("Active"),
                                                kv([("Relationship Role", " ".join(pill(r, "blue") for r in ["Referrer", "Client Manager", "Billing Party"])),
                                                    ("Start Date", "1 Jul 2026"), ("Primary Contact", "Linda Brown"), ("Notes", "Referred by Linda. Ongoing broker support.")], k="120px")),
                      acts=btn("", None, icon="more-v", size="xs"), hcls="plain")
    rel_card = card("Relationships &amp; Agreements",
                    tabs([("Relationships", "", None), ("Commercial Agreements", "", M2_CA), ("Client Pricing", "", M2_PS), ("Referral History", "", AG_LINK)],
                         "Relationships", "sub") + g("1.5fr 1fr", card("Current Relationships (3)", rel_tbl, hcls="plain", bcls="flush"), rel_detail),
                    icon="link", color="purple", sub="View referral source, broker/intermediary, organisations/suppliers and commercial agreements for this client.",
                    acts=btn("Link Relationship", None, kind="primary", icon="plus"))
    body = head + fund_tabs("Estimates", ["Funding Movements"]) + cards + est_list + '<div class="mt"></div>' + detail + '<div class="mt"></div>' + rel_card
    return page("Estimates", "Funding & Budgets", body, "fund")


def funding_plans():
    cards = scards(scard("file", "blue", "Current Funding Plan", "FP-2026-0021", ""),
                   scard("check-circle", "green", "Plan Status", '<span class="green" style="font-size:17px">Active / Approved</span>', ""),
                   scard("calendar", "purple", "Plan Period", '<span class="nowrap" style="font-size:16px">1 Oct 2026 – 31 Dec 2026</span>', "92 days (Q4 2026)"),
                   scard("box", "orange", "Total Planned Budget", "$24,580.00", ""),
                   scard("pie", "green", "Remaining Planned Balance", '<span class="green">$24,580.00</span>', "100% of planned budget"))
    current = card("Current Funding Plan", g("1fr 1.1fr",
        kv([("Funding Plan ID", "FP-2026-0021"), ("Program", "Support at Home (SAH)"), ("Linked Estimate", a("EST-2026-001", P["6.3"], "lnk u")),
            ("Linked Budget Plan", a("BP-2026-001", P["6.2"], "lnk u")), ("Effective From", "1 Oct 2026"), ("Effective To", "31 Dec 2026"),
            ("Plan Period", "92 days (Q4 2026)"), ("Review Date", "15 Dec 2026")], k="140px"),
        kv([("Approval Status", pill("Approved", "green", "check-circle", "round")), ("Funding Source", "Services Australia"), ("Prepared By", "John Smith"),
            ("Approved By", "Sarah Wilson"), ("Approved Date", "15 Sep 2026"), ("Review Frequency", "Quarterly"), ("Next Review Date", "15 Dec 2026"),
            ("Plan Objective", '<div class="callout" style="color:#334155">To provide ongoing support with daily living activities, community participation and maintain independence at home.</div>')], k="130px")),
        icon="file", acts=btn("View Linked Estimate", P["6.3"], size="xs") + btn("View Budget Plan", P["6.2"], size="xs") + btn("Review Plan", None, size="xs") + btn("Export Plan", None, icon="download", size="xs"),
        hcls="plain")
    status_ = card("Funding Plan Status", kv([("Status", pill("Active", "green", "check-circle", "round")), ("Approval Status", pill("Approved", "green", "check-circle", "round")),
                                              ("Review Frequency", "Quarterly"), ("Next Review Date", '<span class="row">%s 15 Dec 2026</span>' % ic("calendar", "blue")),
                                              ("Version", "Current Version 2"), kv_link("Linked Estimate", "EST-2026-001", P["6.3"], "file"),
                                              kv_link("Linked Budget Plan", "BP-2026-001", P["6.2"], "file"), ("Total Linked Services", "9 services"),
                                              ("Alerts", pill("No critical issues", "green", "check-circle", "round"))], k="150px", cls="lines"), icon="settings", hcls="plain")
    alloc = card("Planned Funding Allocation", table(["#", "Service Category", "Allocated Budget", "Planned Units", "Planned Spend", "Active Services", "Status"], [
        [str(i), c, b_, u, p, s, st("On Track")] for i, (c, b_, u, p, s) in enumerate([
            ("Personal Care", "$8,000.00", "160 hrs", "$6,400.00", "2"), ("Domestic Assistance", "$6,000.00", "120 hrs", "$2,400.00", "2"),
            ("Transport", "$3,000.00", "60 trips", "$1,200.00", "1"), ("Allied Health", "$7,000.00", "24 hrs", "$3,600.00", "2"),
            ("Social Support", "$4,000.00", "30 hrs", "$1,800.00", "1"), ("Equipment &amp; AT / HM", "$5,000.00", "10 items", "$5,000.00", "1")], 1)],
        "compact", foot=["", "Total", "$24,580.00", "-", "$24,580.00", "9", "-"]), icon="grid", hcls="plain", bcls="flush")
    versions = card("Plan Versions &amp; History", table(["Version", "Effective Period", "Status", "Approved Date", "Notes"], [
        ["2", "1 Oct 2026 – 31 Dec 2026", st("Active"), "15 Sep 2026", "Updated service mix"],
        ["1", "1 Jul 2026 – 30 Sep 2026", st("Superseded"), "20 Jun 2026", "Initial plan for Q3 2026"],
        ["0", "1 Apr 2026 – 30 Jun 2026", st("Superseded"), "15 Mar 2026", "Original plan"]], "compact"), icon="history", hcls="plain", bcls="flush")
    linked = card("Linked Services from Funding Plan", table(["#", "Service Name", "Category", "Frequency", "Duration", "Planned Cost", "Status"], [
        [str(i), a(n, P["5"], "lnk"), c, f, d, p, pill("Active", "green", "check-circle", "round")] for i, (n, c, f, d, p) in enumerate([
            ("Personal Care (Home)", "Personal Care", "Weekly", "1.0 hr", "$2,080.00"), ("Shower Assistance", "Personal Care", "Weekly", "1.5 hrs", "$3,120.00"),
            ("Household Cleaning", "Domestic Assistance", "Weekly", "2.0 hrs", "$2,080.00"), ("Community Access", "Transport", "Weekly", "1 trip", "$1,040.00"),
            ("Physiotherapy", "Allied Health", "Fortnightly", "1.0 hr", "$3,600.00")], 1)], "compact"), icon="grid", hcls="plain", bcls="flush")
    body = fund_tabs("Funding Plans") + cards + g("2fr 1fr", current, status_) + '<div class="mt"></div>' + g("1.1fr 1fr", alloc, versions) + '<div class="mt"></div>' + linked
    return page("Funding Plans", "Funding & Budgets", body, "fund")


def tall_card(icon, color, title, sub, value, pct="", vcls="", target=None):
    """6.5's cards: icon + title/subtitle on top, value and percentage centred underneath."""
    tag, href = ("a", ' href="%s"' % L(target)) if target else ("div", "")
    return ('<%s class="stat tall"%s><div class="row top" style="gap:10px"><span class="ib %s lg">%s</span><div><div class="l b">%s %s</div>'
            '<div class="s">%s</div></div></div><div class="center"><div class="v %s" style="font-size:24px;margin-top:6px">%s</div><div class="s">%s</div></div></%s>') % (
        tag, href, color, ic(icon), title, ic("info", "muted", "width:13px;height:13px"), sub, vcls, value, pct, tag)


def actual_vs_plan():
    cards = '<div class="stats" style="--n:5">%s</div>' % "".join([
        tall_card("file", "green", "Total Approved SA Funding", "Official government-approved funding", "$45,000.00", "", "green"),
        tall_card("bars", "purple", "Planned Budget", "(from Estimate / Funding Plan)<br>Current planned spend", "$24,580.00", "54.6% of approved funding", "", P["6.4"]),
        tall_card("box", "", "Actual Used", "Confirmed actual usage", "$8,420.00", "18.7% of approved funding"),
        tall_card("chart-box", "orange", "Forecast End-of-Period Spend", "Projected based on actuals + plan", "$22,900.00", "50.9% of approved funding"),
        tall_card("pie", "red", "Forecast Remaining SA Funding", "Approved funding less forecast spend", "$22,100.00", "49.1% of approved funding", "green")])
    cats = [("Personal Care", "$9,000.00", "$2,000.00", "$680.00", "$880.00", "$8,120.00", "On Track"), ("Domestic Assistance", "$8,000.00", "$2,400.00", "$900.00", "$1,200.00", "$6,800.00", "On Track"),
            ("Transport", "$5,000.00", "$1,200.00", "$320.00", "$520.00", "$4,480.00", "On Track"), ("Allied Health", "$12,000.00", "$3,600.00", "$1,200.00", "$3,000.00", "$9,000.00", "On Track"),
            ("Social Support", "$6,000.00", "$800.00", "$160.00", "$160.00", "$5,840.00", "On Track"), ("Equipment &amp; AT / HM", "$5,000.00", "$14,580.00", "$5,160.00", "$6,860.00", "-$1,860.00", "Watch")]
    by_cat = card("Actual vs Plan by Service Category", table(
        ["Service Category", "SA Budget Approved<br><small>(Official funding)</small>", "Planned Budget<br><small>(from Estimate / Funding Plan)</small>", "Actual Used<br><small>(Confirmed usage)</small>",
         "Forecast Spend<br><small>(Projected end of period)</small>", "Forecast Remaining<br><small>(Approved less forecast)</small>", "Status"],
        [[a(c, P["5"], "lnk u"), b_, p, u, f, money(r), st(s)] for c, b_, p, u, f, r, s in cats], "compact wrap",
        foot=["Total", "$45,000.00", "$24,580.00", "$8,420.00", "$22,900.00", '<span class="green">$22,100.00</span>', st("On Track")]), icon="box", hcls="plain", bcls="flush")
    howto = card("How to Read These Numbers", num_steps([
        ("var(--green)", "SA Budget Approved", "Official government-approved funding available for this client (from Services Australia)."),
        ("var(--purple)", "Planned Budget", "Current estimate / funding plan allocation for each service category."),
        ("var(--primary)", "Actual Used", "Real services already delivered / used."),
        ("var(--orange)", "Forecast Spend", "Projected end-of-period spend if current pattern continues (based on actuals to date and the plan).")]), icon="info", hcls="plain")
    act = [("Household Cleaning", "Domestic Assistance", "Weekly<br>1 Oct - 31 Dec 2026", "$2,400.00", "$900.00", "$1,200.00", "FP-2026-0021", "On Track"),
           ("Physiotherapy", "Allied Health", "Weekly<br>1 Oct - 31 Dec 2026", "$3,600.00", "$1,200.00", "$3,000.00", "EST-2026-003", "On Track"),
           ("Personal Care (Home)", "Personal Care", "Weekly<br>1 Oct - 31 Dec 2026", "$2,000.00", "$680.00", "$880.00", "FP-2026-0021", "On Track"),
           ("Community Access", "Transport", "Ad hoc<br>1 Oct - 31 Dec 2026", "$1,200.00", "$320.00", "$520.00", "FP-2026-0021", "On Track"),
           ("Shower Chair", "Equipment &amp;<br>AT / HM", "One-off<br>1 Oct 2026", "$800.00", "$800.00", "$800.00", "EST-2026-003", "Completed"),
           ("Move Well Physio", "Allied Health", "Weekly<br>1 Oct - 31 Dec 2026", "$1,800.00", "$1,200.00", "$1,800.00", "EST-2026-003", "On Track")]
    activity_ = card("Actual Service Activity", table(
        ["#", "Service Name", "Category", "Date Range / Frequency", "Planned Budget", "Actual Used", "Forecast Spend", "Linked Plan / Estimate", "Status"],
        [[str(i), a(r[0], P["5"], "lnk u"), r[1], '<span class="xs nowrap">%s</span>' % r[2], r[3], r[4], r[5],
          a(r[6], P["6.4"] if r[6].startswith("FP") else P["6.3"], "lnk u"), pill(r[7], "green" if r[7] == "On Track" else "gray", "check-circle", "round")]
         for i, r in enumerate(act, 1)], "compact wrap"),
        icon="calendar", acts=sel_("1 Oct 2026 - 31 Dec 2026", w="200px") + btn("", None, icon="filter", size="sm"), hcls="plain", bcls="flush")
    forecast = card("Forecast Remaining by Category", usage([
        ("Personal Care", 90, "#2563eb", "$8,120 / $9,000", "90%"), ("Domestic Assistance", 85, "#2563eb", "$6,800 / $8,000", "85%"),
        ("Transport", 90, "#2563eb", "$4,480 / $5,000", "90%"), ("Allied Health", 75, "#2563eb", "$9,000 / $12,000", "75%"),
        ("Social Support", 97, "#2563eb", "$5,840 / $6,000", "97%"), ("Equipment &amp; AT / HM", 6, "#ef4444", '<span class="red">-$1,860 / $5,000</span>', '<span class="red">0%</span>')], "130px"),
        icon="chart-box", hcls="plain")
    controls = card("Forecast &amp; Controls", kv([("Linked Funding Plan", a("FP-2026-0021", P["6.4"], "lnk u")), ("Linked Estimate", a("EST-2026-003", P["6.3"], "lnk u")),
                                                  ("Review Frequency", "Quarterly"), ("Next Review Date", "15 Dec 2026"), ("Current Status", pill("On Track", "green", "check-circle", "round"))], k="140px", cls="lines") +
                    '<div class="mt">%s</div>' % callout("", "Forecast spend is within the total approved SA funding. $22,100.00 remaining (49.1% of approved funding).", "ok", "check-circle"),
                    icon="settings", hcls="plain")
    body = fund_tabs("Actual vs Plan") + cards + g("1.9fr 1fr", by_cat, howto) + '<div class="mt"></div>' + g("1.9fr 1fr", activity_, stack(forecast, controls))
    return page("Actual vs Plan", "Funding & Budgets", body, "fund")


# ---------------------------------------------------------------------------
# Billing
# ---------------------------------------------------------------------------
def bill_cards():
    return scards(scard("file", "blue", "Total Invoiced (This Period)", "$6,500.00", "1 Sep 2026 - 30 Sep 2026"),
                  scard("check-circle", "green", "Total Paid", "$4,200.00", '<span class="green">64.6% paid</span>'),
                  scard("clock", "orange", "Outstanding", "$2,300.00", '<span class="red">35.4% outstanding</span>'),
                  scard("file", "purple", "Total Invoices", "4", "6 items • 2 paid • 1 partial • 1 unpaid"))


def bill_filters(extra="", ph="Search invoice no., description, supplier..."):
    return card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s<span class="sp"></span>%s%s%s</div>' % (
        fsel("Period", "Current Month (Sep 2026)", "210px"), fsel("Invoice Type", "All Types", "160px"), fsel("Status", "All Statuses", "160px"),
        search_box(ph, "300px"), btn("Export", None, icon="download"), extra))


def billing():
    rows = [("INV-100234", "03 Sep 2026", "HealthAid Pty Ltd", "Personal Care Services", "SAH", "$2,600.00", "$2,600.00", "$0.00", "Paid", "Claimed", "Linked"),
            ("INV-100235", "10 Sep 2026", "HomeCare Supplies", "Domestic Assistance", "SAH", "$2,400.00", "$1,200.00", "$1,200.00", "Partially Paid", "Claimed", "Partial"),
            ("INV-100236", "17 Sep 2026", "Clean &amp; Co", "Respite Care Services", "Client", "$1,500.00", "$0.00", "$1,500.00", "Unpaid", "Not Claimed", "Not Linked"),
            ("INV-100237", "22 Sep 2026", "Transit Solutions", "Transport Services", "SAH", "$1,800.00", "$400.00", "$1,400.00", "Partially Paid", "Claimed", "Linked")]
    tbl = table(["Invoice No.", "Invoice Date", "Supplier / Provider", "Description", "Type", "Total (Inc. GST)", "Paid", "Outstanding", "Status", "Claim Status", "PO Status", "Actions"], [
        [r[0], r[1], r[2], '<span class="blue">%s</span>' % r[3], pill(r[4], "blue" if r[4] == "SAH" else "purple"), "<b>%s</b>" % r[5],
         pill(r[6], "green" if r[6] == r[5] else ("yellow" if r[6] != "$0.00" else "gray")), "<b>%s</b>" % r[7], st(r[8]), st(r[9]),
         a(st(r[10]), P["8"]) if r[10] != "Not Linked" else st(r[10]), ic("more-v", "blue")] for r in rows], "compact", hrefs=[P["7.1"]] * 4, check=True)
    listing = card(None, bill_tabs("Invoices") + tbl + cpager("Showing 1 – 4 of 4 invoices", rows="10"), bcls="flush")
    breakdown = card("Invoice Breakdown (This Period)", '<div class="row" style="gap:16px">%s%s</div>' % (
        donut([(4400, "#2563eb"), (1500, "#a855f7"), (600, "#9ca3af")], "$6,500", "Total Invoiced", 130, 7),
        legend([("#2563eb", "SAH Services<br><small class='muted'>3 invoices • 4 items</small>", "$4,400.00 &nbsp;67.7%"),
                ("#a855f7", "Client Services<br><small class='muted'>1 invoice • 1 item</small>", "$1,500.00 &nbsp;23.1%"),
                ("#9ca3af", "Other<br><small class='muted'>0 invoices • 1 item</small>", "$600.00 &nbsp;9.2%")])), icon="file", hcls="plain")
    status_ = card("Invoice Status", '<div class="g" style="--cols:1fr 1fr"><div><div class="vbars" style="--h:120px">%s</div><div class="vlabels">%s</div></div>%s</div>' % (
        "".join('<div><i style="height:%d%%;background:%s"></i></div>' % (h, c) for h, c in [(84, "#16a34a"), (32, "#f59e0b"), (30, "#ef4444")]),
        "".join("<span>%s</span>" % l_ for l_ in ["Paid", "Partially Paid", "Unpaid"]),
        legend([("#16a34a", "Paid", "$4,200.00 (64.6%)"), ("#f59e0b", "Partially Paid", "$1,600.00 (24.6%)"), ("#ef4444", "Unpaid", "$1,500.00 (23.1%)")])),
        icon="list", hcls="plain")
    claims = card("Claim Status", '<div class="row" style="gap:16px">%s%s</div>' % (
        donut([(4400, "#16a34a"), (1500, "#ef4444"), (600, "#9ca3af")], "$4,400", "Claimed", 130, 7),
        legend([("#16a34a", "Claimed<br><small class='muted'>3 invoices • 4 items</small>", "$4,400.00 (67.7%)"),
                ("#ef4444", "Not Claimed<br><small class='muted'>1 invoice • 1 item</small>", "$1,500.00 (23.1%)"),
                ("#9ca3af", "Not Required<br><small class='muted'>0 invoices • 1 item</small>", "$600.00 (9.2%)")])), icon="target", hcls="plain")
    recent = card("Recent Activity", table(["Date", "Activity", "Details", "By"], [
        ["22 Sep 2026", "Payment received", "$400.00 applied to INV-100237 (Transport Services)", "by System"],
        ["17 Sep 2026", "Invoice created", "INV-100236 (Respite Care Services) - $1,500.00", "by John Smith"],
        ["10 Sep 2026", "Payment received", "$1,200.00 applied to INV-100235 (Domestic Assistance)", "by System"]], "compact"),
        icon="clock", acts=btn("View All", P["7.1"], size="xs", icon_r="arrow-r"), hcls="plain", bcls="flush")
    body = bill_cards() + bill_filters(btn("Add Invoice", None, kind="primary", icon="plus")) + '<div class="mt"></div>' + listing + \
        '<div class="mt"></div>' + g("1fr 1fr 1fr", breakdown, status_, claims) + '<div class="mt"></div>' + recent
    return page("Billing — Invoices", "Billing", body, "bill")


def transactions():
    cards = scards(scard("file", "blue", "Total Invoiced (This Period)", "$12,850.00", "1 Sep 2026 – 30 Sep 2026"),
                   scard("file", "purple", "Total Claimed", "$9,250.00", '<span class="green">72% of invoiced</span>'),
                   scard("check-circle", "green", "Total Paid", "$8,050.00", '<span class="green">63% of invoiced</span>'),
                   scard("clock", "orange", "Outstanding", "$4,800.00", "37% of invoiced"))
    filt = card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s<span class="sp"></span>%s%s%s</div>' % (
        fsel("Period", "Current Month (Sep 2026)", "205px"), fsel("Invoice Type", "All Types", "140px"), fsel("Claim Status", "All Claim Statuses", "160px"),
        fsel("Payment Status", "All Payment Statuses", "175px"), search_box("Search transaction ID, service, code...", "200px"),
        btn("Export", None, icon="download"), btn("Create Invoice", None, kind="primary", icon="plus")))
    tx = [("INV-100245", "TXN-000781", "01 Sep 2026", "Personal Care", "Personal Care - Morning Support", "PC001", "1.00", "$150.00", "$165.00", "Claimed", "Paid", "CLM-889123"),
          ("INV-100245", "TXN-000782", "03 Sep 2026", "Domestic Assistance", "Household Cleaning (2 hrs)", "DA002", "2.00", "$85.00", "$187.00", "Claimed", "Partially Paid", "PMT-772001"),
          ("INV-100246", "TXN-000783", "05 Sep 2026", "Respite Care", "Community Access Support", "RC004", "4.00", "$70.00", "$308.00", "Claimed", "Paid", "CLM-889456"),
          ("INV-100246", "TXN-000784", "10 Sep 2026", "Nursing Services", "Registered Nurse Visit", "NS001", "1.00", "$200.00", "$220.00", "Not Claimed", "Unpaid", "-"),
          ("INV-100247", "TXN-000785", "12 Sep 2026", "Personal Care", "Evening Personal Care", "PC002", "1.00", "$150.00", "$165.00", "Claimed", "Paid", "CLM-889789"),
          ("INV-100247", "TXN-000786", "16 Sep 2026", "Domestic Assistance", "Laundry Assistance", "DA003", "1.00", "$90.00", "$99.00", "Partially Claimed", "Partially Paid", "CLM-889790"),
          ("INV-100248", "TXN-000787", "18 Sep 2026", "Transport", "Transport to Appointment", "TR001", "2.00", "$60.00", "$132.00", "Claimed", "Paid", "CLM-890001"),
          ("INV-100248", "TXN-000788", "21 Sep 2026", "Allied Health", "Physiotherapy Session", "AH001", "1.00", "$180.00", "$198.00", "Not Claimed", "Unpaid", "-"),
          ("INV-100249", "TXN-000789", "23 Sep 2026", "Respite Care", "In-Home Respite (3 hrs)", "RC003", "3.00", "$70.00", "$231.00", "Claimed", "Paid", "CLM-890234"),
          ("INV-100249", "TXN-000790", "27 Sep 2026", "Personal Care", "Weekend Personal Care", "PC001", "1.00", "$150.00", "$165.00", "Claimed", "Partially Paid", "PMT-772567")]
    tbl = table(["Invoice No.", "Transaction ID", "Service Date", "Service Category", "Service Name / Description", "Service Code", "Qty", "Unit Rate", "Total (Inc. GST)", "Claim Status", "Payment Status", "Claim Ref / Payment Ref", "Actions"],
                [[a(r[0], P["7"], "lnk"), r[1], r[2], r[3], '<span class="blue">%s</span>' % r[4], r[5], r[6], r[7], "<b>%s</b>" % r[8], st(r[9]), st(r[10]), r[11], ic("more-v", "blue")] for r in tx],
                "compact nowrap", check=True)
    listing = card(None, bill_tabs("Transaction Details") +
                   '<div style="padding:8px 12px">%s</div>' % callout("", "This tab shows detailed invoice items / service transactions for each invoice. Each row represents a service delivered and may be part of a multi-item invoice.") +
                   tbl + cpager("Showing 1 – 10 of 28 transactions", ("1", "2", "3"), "10"), bcls="flush")
    summary = card("Transaction Status Summary", '<div class="row" style="gap:14px">%s%s</div>' % (
        donut([(18, "#16a34a"), (4, "#f59e0b"), (6, "#ef4444")], "28", "Transactions", 115, 7),
        legend([("#16a34a", "Claimed", "18 &nbsp;64%"), ("#f59e0b", "Partially Claimed", "4 &nbsp;14%"), ("#ef4444", "Not Claimed", "6 &nbsp;21%")])), icon="file", hcls="plain")
    cat = card("Category Breakdown (This Period)", '<div class="row" style="gap:14px">%s%s</div>' % (
        donut([(4290, "#2563eb"), (2860, "#7c3aed"), (2310, "#3b82f6"), (418, "#f59e0b"), (132, "#f97316"), (2840, "#c4b5fd")], "$12,850", "Total Invoiced", 115, 7),
        legend([("#2563eb", "Personal Care", "$4,290.00 33%"), ("#7c3aed", "Domestic Assistance", "$2,860.00 22%"), ("#3b82f6", "Respite Care", "$2,310.00 18%"),
                ("#f59e0b", "Nursing Services", "$418.00 3%"), ("#f97316", "Transport", "$132.00 1%"), ("#c4b5fd", "Allied Health", "$2,840.00 22%")])), icon="target", hcls="plain")
    pay = card("Payment vs Outstanding", '<div class="vbars" style="--h:120px"><div><b>$8,050</b><i style="height:82%%;background:#16a34a"></i></div><div><b>$4,800</b><i style="height:49%%;background:#ef4444"></i></div></div><div class="vlabels"><span>Paid<br>(16 transactions)</span><span>Outstanding<br>(12 transactions)</span></div>',
               icon="target", hcls="plain")
    recent = card("Recent Transaction Activity", "".join(
        '<div class="row xs" style="padding:5px 0;border-bottom:1px solid var(--line-soft)">%s<span style="width:70px">%s</span><span style="flex:1">%s</span><span class="blue">%s</span><b style="width:60px" class="right">%s</b></div>' % (
            ic("clock", "blue"), d, t, inv, amt) for d, t, inv, amt in [
            ("27 Sep 2026", "Invoice item added", "INV-100249", "$165.00"), ("23 Sep 2026", "Payment received", "INV-100249", "$231.00"),
            ("21 Sep 2026", "Invoice item added", "INV-100248", "$198.00"), ("18 Sep 2026", "Claim submitted", "INV-100248", "$132.00"),
            ("16 Sep 2026", "Payment received", "INV-100247", "$99.00")]), icon="target", acts=btn("View All", None, size="xs", icon_r="arrow-r"), hcls="plain")
    body = cards + filt + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + g("1fr 1.25fr 0.8fr 1.1fr", summary, cat, pay, recent)
    return page("Billing — Transaction Details", "Billing", body, "bill71")


def _impact(rows):
    return '<table class="tbl compact"><tbody>%s</tbody></table>' % "".join(
        '<tr%s><td>%s</td><td class="right">%s</td></tr>' % (' class="b"' if b_ else "", l_, money(v)) for l_, v, b_ in rows)


def adjustments():
    rows = [("15 Sep 2026", "ADJ-2026-001", "INV-100234", "CR-2026-04567", "12 Sep 2026", "PC-001", "Additional hours approved", "$200.00"),
            ("10 Sep 2026", "ADJ-2026-002", "INV-100235", "CR-2026-04568", "08 Sep 2026", "DA-001", "Rate adjustment by SAH", "-$200.00"),
            ("05 Sep 2026", "ADJ-2026-003", "INV-100236", "CR-2026-04569", "28 Aug 2026", "RC-001", "Quantity adjustment by SAH", "$150.00"),
            ("02 Sep 2026", "ADJ-2026-004", "INV-100237", "CR-2026-04570", "25 Aug 2026", "TR-001", "Service date correction", "-$50.00")]
    tbl = table(["Adjustment Date", "Reference No.", "Related Invoice No.", "Claim Reference", "Service Date", "Service Code", "Description", "Amount (Inc. GST)", "Source", "Status", "Actions"], [
        [r[0], '<span class="blue">%s</span>' % r[1], a(r[2], P["7"], "lnk"), '<span class="blue">%s</span>' % r[3], r[4], r[5], '<span class="blue">%s</span>' % r[6],
         '<b class="%s">%s</b>' % ("red" if r[7].startswith("-") else "green", r[7]), pill("SAH", "blue"), st("Applied"), ic("more-v", "blue")] for r in rows],
        "compact", check=True, sel=1)
    listing = card(None, bill_tabs("Adjustments") + tbl + cpager("Showing 1 – 4 of 4 adjustments", rows="10"), bcls="flush")
    left = g("1fr 1fr", kv([("Related Invoice", a("INV-100235", P["7"], "lnk")), ("Claim Reference", "CR-2026-04568"), ("Invoice Type", "SAH"),
                            ("Service Date", "08 Sep 2026"), ("Service Code", "DA-001 (Domestic Assistance)")], k="120px", cls="blue"),
             kv([("Adjustment Date", "10 Sep 2026"), ("Amount (Inc. GST)", '<b class="red" style="font-size:16px">-$200.00</b>'), ("Source", "SAH (Services Australia)"),
                 ("Description", "Rate adjustment by SAH"), ("Status", st("Applied", ""))], k="130px", cls="blue"))
    impact = card("Adjustment Impact", _impact([("Original Claimed Amount", "$1,500.00", False), ("Adjustment Amount", "-$200.00", False), ("Revised Claimed Amount", "$1,300.00", True),
                                                ("Original Paid Amount", "$1,500.00", False), ("Adjustment Paid Amount", "-$200.00", False), ("Revised Paid Amount", "$1,300.00", True)]),
                  hcls="plain", cls="tint")
    linked = '<div class="b ink mt">Linked Transactions</div>' + table(["Date", "Type", "Reference", "Description", "Amount (Inc. GST)", "Balance", "Status"], [
        ["01 Sep 2026", "Original Claim", "CR-2026-04568", "Domestic Assistance", "$1,500.00", "$1,500.00", st("Paid")],
        ["10 Sep 2026", "Adjustment", "ADJ-2026-002", "Rate adjustment by SAH", money("-$200.00"), "$1,300.00", st("Paid")]], "compact")
    detail = '<section class="card" style="border-left:3px solid var(--primary)"><div class="card-b"><div class="row">%s<b class="ink" style="font-size:20px">ADJ-2026-002</b>%s<span class="sp"></span>%s%s</div><div class="mt">%s</div>%s</div></section>' % (
        ib("file", "", "lg"), st("Applied", ""), btn("View in Statement History", P["14"], icon="history", size="sm"), btn("", None, icon="more-v", size="sm"),
        g("1.6fr 1fr", left, impact), linked)
    body = bill_cards() + bill_filters() + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + detail
    return page("Billing — Adjustments", "Billing", body, "bill")


def amendments():
    rows = [("18 Sep 2026", "AMD-2026-001", "CR-2026-04568", "INV-100235", "08 Sep 2026", "DA-001", "Service quantity amended by SAH", "$400.00", "$350.00", "-$50.00"),
            ("12 Sep 2026", "AMD-2026-002", "CR-2026-04569", "INV-100236", "28 Aug 2026", "RC-001", "Service code correction by SAH", "$600.00", "$600.00", "$0.00"),
            ("28 Aug 2026", "AMD-2026-003", "CR-2026-04570", "INV-100237", "25 Aug 2026", "TR-001", "Units reduced after review by SAH", "$300.00", "$250.00", "-$50.00"),
            ("20 Aug 2026", "AMD-2026-004", "CR-2026-04571", "INV-100234", "12 Aug 2026", "PC-001", "Travel claim amended by SAH", "$200.00", "$180.00", "-$20.00")]
    tbl = table(["Amendment Date", "Amendment No.", "Claim Reference", "Related Invoice No.", "Service Date", "Service Code", "Description", "Original Amount", "Amended Amount", "Difference", "Status", "Actions"], [
        [r[0], '<span class="blue">%s</span>' % r[1], '<span class="blue">%s</span>' % r[2], a(r[3], P["7"], "lnk"), r[4], r[5], '<span class="blue">%s</span>' % r[6], r[7], r[8],
         "<b>%s</b>" % money(r[9]), st("Processed"), ic("more-v", "blue")] for r in rows], "compact", check=True, sel=1)
    listing = card(None, bill_tabs("Amendments") + tbl + cpager("Showing 1 – 4 of 4 amendments", rows="10"), bcls="flush")
    details = kv([("Claim Reference", "CR-2026-04569"), ("Related Invoice", a("INV-100236", P["7"], "lnk")), ("Invoice Type", "SAH"), ("Service Date", "28 Aug 2026"),
                  ("Service Code", "RC-001 (Respite Care)"), ("Amendment Date", "12 Sep 2026"), ("Processed Date", "14 Sep 2026"), ("Source", "Services Australia (PRODA)"),
                  ("Description", "Service code correction by SAH"), ("Status", st("Processed", ""))], k="130px", cls="blue")
    amounts = stack(card("Amount Details (Inc. GST)", _impact([("Original Claimed Amount", "$600.00", False), ("Amended Claimed Amount", "$600.00", False), ('<span class="hl">Difference</span>', "$0.00", True)]), hcls="plain", cls="tint"),
                    card("Payment Impact", _impact([("Original Paid Amount", "$480.00", False), ("Amended Paid Amount", "$480.00", False), ("Difference", "$0.00", True)]), hcls="plain", cls="tint"))
    related = stack(card("Related Records", kv([("Invoice", a("INV-100236 " + ic("ext"), P["7"], "lnk u")), ("Claim Reference", a("CR-2026-04569 " + ic("ext"), P["7.1"], "lnk u")),
                                                ("Service", "Respite Care Services"), ("Client", a("Mary Smith (CL-000123)", P["1"], "lnk"))], k="120px", cls="blue"), hcls="plain", cls="tint"),
                    card("Documents", "".join('<div class="row" style="padding:5px 0"><span class="blue small">%s</span><span class="sp"></span><span class="small">14 Sep 2026</span>%s</div>' % (d, ic("download", "blue"))
                                              for d in ["PRODA Amendment Statement", "Claim Line Details (XML)"]), hcls="plain", cls="tint"))
    history = tabs([("Claim Line History", "", None), ("Notes (0)", "", None)], "Claim Line History", "sub") + table(
        ["Date", "Event Type", "Reference", "Claimed Amount", "Paid Amount", "Balance", "Description", "Source"], [
            ["28 Aug 2026", "Original Claim", "CR-2026-04569", "$600.00", "$480.00", "$120.00", "Original claim submitted", "PRODA"],
            ["14 Sep 2026", "Amendment", "AMD-2026-002", "$600.00", "$480.00", "$120.00", "Service code correction by SAH", "Services Australia"]], "compact")
    detail = '<section class="card" style="border-left:3px solid var(--primary)"><div class="card-b"><div class="row">%s<b class="ink" style="font-size:20px">AMD-2026-002</b>%s<span class="sp"></span>%s%s</div><div class="mt">%s</div><div class="mt">%s</div></div></section>' % (
        ib("file", "", "lg"), st("Processed", ""), btn("View in Statement History", P["14"], icon="history", size="sm"), btn("", None, icon="more-v", size="sm"),
        g("1.2fr 1fr 1fr", details, amounts, related), history)
    body = bill_cards() + bill_filters(ph="Search amendment no., claim reference, invoice no., description...") + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + detail
    return page("Billing — Amendments", "Billing", body, "bill")


def purchase_orders():
    cards = scards(scard("file", "purple", "Total Purchase Orders", "4", "All programs"),
                   scard("check-circle", "green", "Approved Value (This Period)", "$24,500.00", "Total PO value (excl. GST)"),
                   scard("file", "blue", "Supplier / Third-Party Invoices", "3", "Linked to purchase orders", P["7"]),
                   scard("clock", "orange", "Remaining to Invoice", "$7,700.00", "Across 4 purchase orders"))
    pos = [("PO-2026-001", "01 Sep 2026", "Personal Care Support", "$8,000.00", "$8,000.00", "$0.00", "Closed"),
           ("PO-2026-002", "05 Sep 2026", "Domestic Assistance", "$6,000.00", "$3,800.00", "$2,200.00", "Partially Invoiced"),
           ("PO-2026-003", "10 Sep 2026", "Respite Care Services", "$7,500.00", "$5,000.00", "$2,500.00", "Open"),
           ("PO-2026-004", "18 Sep 2026", "Transport Solutions", "$3,000.00", "$0.00", "$3,000.00", "On Hold")]
    po_tbl = table(["PO No.", "Issue Date", "Description", "Program", "Total Value", "Invoiced", "Remaining", "Status"], [
        [r[0], r[1], '<span class="blue">%s</span>' % r[2], "SAH", "<b>%s</b>" % r[3], "<b>%s</b>" % r[4], "<b>%s</b>" % r[5], st(r[6])] for r in pos],
        "compact tight tiny", check=True, sel=1)
    po_list = card("Purchase Orders", '<div class="row wrap" style="padding:0 12px 10px;align-items:flex-end">%s%s%s%s</div>' % (
        fsel("Program", "All Programs", "120px"), fsel("Status", "All Statuses", "120px"), fsel("Period", "Current Year (2026)", "140px"), search_box("Search PO number, description...", "200px")) +
        po_tbl + cpager("Showing 1 – 4 of 4 purchase orders", rows="10"),
        icon="file", acts=btn("Create Purchase Order", None, kind="primary", icon="plus"), hcls="plain", bcls="flush")
    items = [("HC-001", "General House Cleaning", "40", "$60.00", "$2,400.00", "$2,400.00", "$0.00", "Fully Invoiced"),
             ("HC-002", "Heavy Cleaning (Monthly)", "10", "$65.00", "$650.00", "$650.00", "$0.00", "Fully Invoiced"),
             ("HC-003", "Laundry Assistance", "20", "$55.00", "$1,100.00", "$550.00", "$550.00", "Partially Invoiced"),
             ("HC-004", "Shopping Assistance", "20", "$55.00", "$1,100.00", "$200.00", "$900.00", "Partially Invoiced"),
             ("HC-005", "Meal Preparation", "10", "$75.00", "$750.00", "$0.00", "$750.00", "Not Invoiced")]
    po_detail = card("Purchase Order Details",
                     '<div class="row">%s<b class="ink" style="font-size:22px">PO-2026-002</b>%s</div>' % (ic("file", "blue", "width:24px;height:24px"), st("Partially Invoiced", "lg")) +
                     g("1fr 1fr", kv([("Description", "Domestic Assistance"), ("Program", "Support at Home (SAH)"), ("Issue Date", "05 Sep 2026"), ("Supplier / Provider", "HealthAid Pty Ltd")], k="130px"),
                       kv([("Total Value", "$6,000.00"), ("Invoiced Amount", "$3,800.00 (63%)"), ("Remaining Amount", "$2,200.00 (37%)"), ("Status", st("Partially Invoiced", "")),
                           ("Notes", '<span class="blue">Home cleaning and household tasks</span>')], k="130px")),
                     icon="file", acts=btn("Edit", None, icon="pencil", size="sm") + btn("", None, icon="more-v", size="sm"), hcls="plain")
    lines = card("PO Line Items", table(["#", "Service Code", "Service Name", "Unit Type", "Qty", "Unit Price", "Total Value", "Invoiced", "Remaining", "Invoice Status"], [
        [str(i), r[0], r[1], "Hours", r[2], r[3], r[4], r[5], '<span class="%s">%s</span>' % ("red" if r[6] != "$0.00" else "", r[6]), st(r[7])] for i, r in enumerate(items, 1)],
        "compact tight tiny", foot=["Total", "", "", "", "", "", "$6,000.00", "$3,800.00", "$2,200.00", ""]), icon="file", acts=btn("Add Item", None, icon="refresh", size="sm"), hcls="plain", bcls="flush")
    inv = card("Linked Supplier / Third-Party Invoices",
               '<div style="padding:0 12px 8px">%s</div>' % callout("", "Invoices are issued by the supplier or third party and linked to this purchase order. Invoices are not created from the purchase order.") +
               table(["Invoice No.", "Supplier / Third Party", "Invoice Date", "Amount (Ex. GST)", "Status", "Linked PO Items", "Match Type / Notes"], [
                   [a(n, P["7"], "lnk b"), "HealthAid Pty Ltd", d, amt, st(s), it, mt] for n, d, amt, s, it, mt in [
                       ("INV-100235", "10 Sep 2026", "$2,400.00", "Paid", "Items 1, 2", "Full match"),
                       ("INV-100248", "17 Sep 2026", "$1,400.00", "Paid", "Item 3 (partial), Item 4 (partial)", "Partial match"),
                       ("INV-100276", "25 Sep 2026", "$400.00", "Pending", "Item 4 (partial)", "Partial match")]], "compact"),
               icon="file", hcls="plain", bcls="flush")
    body = cards + g("1fr 1.05fr", po_list, stack(po_detail, lines)) + '<div class="mt"></div>' + inv
    return page("Purchase Orders", "Purchase Orders", body, "po_idf2", zoom="z-sm")


# ---------------------------------------------------------------------------
# Client Contribution
# ---------------------------------------------------------------------------
CC_T = {"All Lines (142)": P["9.1"], "Ready to Invoice (96)": P["9.2"], "Invoiced (22)": P["9.3"], "Waiting for SA (12)": None,
        "Adjustments (8)": P["9.4"], "Amendments (6)": P["9.5"], "Gap / Review (6)": P["9.6"]}
# 9.1–9.3 show "Waiting for SA"; 9.4–9.6 show "Amendments" instead.
CC_A = ["All Lines (142)", "Ready to Invoice (96)", "Invoiced (22)", "Waiting for SA (12)", "Adjustments (8)", "Gap / Review (6)"]
CC_B = ["All Lines (142)", "Ready to Invoice (96)", "Invoiced (22)", "Adjustments (8)", "Amendments (6)", "Gap / Review (6)"]


def cc_chips(chip):
    return link_chips([(c, CC_T[c]) for c in (CC_B if chip in CC_B[3:] else CC_A)], chip)


def cc_top(on=None, period=True):
    top = ('<div class="row" style="justify-content:flex-end;margin-bottom:8px"><span class="small">Period</span>%s<span class="small" style="margin-left:14px">View by</span>%s</div>' % (
        sel_("Sep 2026", w="150px"), sel_("Month", w="110px"))) if period else ""
    return top + kpis(kpi("Total Service Amount", "$12,480.00", "142 lines", "blue", P["9.1"]), kpi("Government Amount (SA)", "$8,960.00", "142 lines", "green", P["9.1"]),
                      kpi("Client Contribution", "$2,840.00", "142 lines", "purple", P["9.1"]), kpi("Ready to Invoice", "$1,960.00", "96 lines", "orange", P["9.2"], on == "ready"),
                      kpi("Already Invoiced", "$520.00", "22 lines", "blue", P["9.3"], on == "inv"), kpi("Gap / Review", "$160.00", "6 lines", "red", P["9.6"], on == "gap"))


def cc_list(title, chip, status_value, tbl, pg, ph="Search service, claim ref...", from_label="Service Date From"):
    filt = '<div class="row wrap" style="align-items:flex-end;margin-bottom:10px">%s%s%s%s%s%s</div>' % (
        fld("Status", sel_(status_value, w="140px")), fld("Category", sel_("All Categories", w="140px")), fld("Service Name", sel_("All Services", w="150px")),
        fld(from_label, date("01/09/2026", w="160px")), fld("To", date("30/09/2026", w="160px")), search_box(ph, "220px"))
    return card(title, filt + cc_chips(chip) + '<div class="mt-s"></div>' + tbl.replace('class="tbl compact', 'class="tbl compact cc-tbl', 1) + pg, hcls="plain")


def ready_checklist(items=None):
    items = items or ["Claim submitted", "SA outcome received", "Adjustment/amendment applied", "Entitlement known", "Hardship status known",
                      "Contribution category known", "Final contribution calculated", "Line reconciled"]
    return checklist([("done", t) for t in items], "plain")


def include_btn():
    return btn("Include in Next Client Contribution Invoice", P["9.2"], kind="primary block")


def cc_all():
    rows = [("01 Sep 2026", "Cleaning", "Independence", "$100.00", "CR-2026-04568", "Paid", "Normal", "$70.00", "$20.00", "$10.00", "Reconciled", "Ready"),
            ("02 Sep 2026", "Nursing", "Clinical", "$120.00", "CR-2026-04569", "Paid", "Normal", "$120.00", "$0.00", "$0.00", "Reconciled", "N/A"),
            ("03 Sep 2026", "Personal Care", "Daily Living", "$90.00", "CR-2026-04570", "Paid", "Adjusted", "$50.00", "$30.00", "$10.00", "Reconciled", "Ready"),
            ("04 Sep 2026", "Cleaning", "Independence", "$100.00", "CR-2026-04571", "Submitted", "Pending", "-", "-", "-", "Waiting for SA", "Not Ready"),
            ("05 Sep 2026", "Nursing", "Clinical", "$80.00", "CR-2026-04572", "Paid", "Amendment", "$60.00", "$15.00", "$5.00", "Reconciled", "Adjustment")]
    tbl = table(["Service Date", "Service Name", "Category", "Service Amount", "Claim Ref", "Claim Status", "SA Outcome", "Govt Amount", "Client Contribution", "Gap", "Recon Status", "Invoice Status", "Actions"],
                [list(r[:5]) + [st(r[5]), st(r[6]) if r[6] != "Pending" else r[6], r[7], r[8], r[9], st(r[10]), st(r[11]), view_btn()] for r in rows], "compact", check=True)
    listing = cc_list("Client Contribution Lines", "All Lines (142)", "All Statuses", tbl, cpager("Showing 1 – 5 of 142 lines", ("1", "2", "3", "4", "5", "…", "29"), "5", center=True))
    line = card("Line Detail", g("1fr 1fr",
        kv([("Client", "Mary Smith"), ("Service Date", "01 Sep 2026"), ("Service Name", "Cleaning"), ("Service Category", "Independence"), ("Service Amount", "$100.00"),
            ("Claim Reference", "CR-2026-04568"), ("Claim Status", st("Paid", "")), ("SA Outcome", st("Normal", "")), ("Reconciliation Status", st("Reconciled", ""))], k="130px"),
        stack(_titled("Amount Breakdown", _impact([("Service Amount", "$100.00", False), ("Government Amount (SA)", "$70.00", False), ("Client Contribution", "$20.00", False),
                                                    ('<span class="red">Unresolved Gap</span>', '<span class="red">$10.00</span>', True)])),
              fld("<b>Gap Classification</b>", sel_("Reclaim from SA")), fld("Reason", inp("Government claim shortfall")),
              btn("Add to Reclaim Queue", P["9.6"], kind="primary"))), hcls="plain")
    adj = card("Adjustments and Amendments", table(["Date", "Type", "Description", "Govt Amount", "Client Amount"], [
        ["01 Sep 2026", "Original", "Initial SA outcome", "$70.00", "$20.00"], ["10 Sep 2026", "Adjustment", "Reduction by SA", "$60.00", "$30.00"],
        ["15 Sep 2026", "Amendment", "Amendment approved", "$70.00", "$20.00"]], "compact tight tiny") +
        '<div class="b ink mt">Contribution Change</div>' + _impact([("Previous Client Contribution", "$30.00", False), ("Revised Client Contribution", "$20.00", False), ("Difference", "-$10.00", True)]) +
        '<div class="mt-s">%s</div>' % callout("", "Client contribution reduced by $10.00. Credit note or adjustment invoice required.", "ok", "check-circle"), hcls="plain")
    ready = card("Invoice Readiness", callout("Ready to Invoice Client", "All conditions met for this line.", "ok", "check-circle") +
                 '<div class="mt-s">%s</div><div class="mt">%s</div>' % (ready_checklist(), include_btn()), hcls="plain")
    body = cc_top() + listing + '<div class="mt"></div>' + g("1.12fr 1fr 0.72fr", line, adj, ready)
    return page("Client Contribution — All Lines", "Client Contribution", body, "po_idf2", burger=True)


def _titled(title, body):
    return '<div><div class="b ink small" style="margin-bottom:4px">%s</div>%s</div>' % (title, body)


def cc_ready():
    rows = [("01 Sep 2026", "Cleaning", "Independence", "CR-2026-04568", "Normal", "$70.00", "$20.00"),
            ("02 Sep 2026", "Nursing", "Clinical", "CR-2026-04569", "Normal", "$120.00", "$30.00"),
            ("03 Sep 2026", "Personal Care", "Daily Living", "CR-2026-04570", "Adjusted", "$50.00", "$30.00"),
            ("04 Sep 2026", "Cleaning", "Independence", "CR-2026-04571", "Normal", "$70.00", "$20.00"),
            ("05 Sep 2026", "Nursing", "Clinical", "CR-2026-04572", "Amendment", "$60.00", "$15.00")]
    tbl = table(["Service Date", "Service Name", "Contribution Category", "Claim Ref", "SA Outcome", "Government Amount", "Client Contribution", "Reconciliation Status", "Invoice Batch", "Invoice Status", "Actions"],
                [list(r[:4]) + [st(r[4]), r[5], r[6], st("Reconciled"), "BATCH-001", st("Ready"), view_btn()] for r in rows], "compact", check=True)
    listing = cc_list("Client Contribution Lines", "Ready to Invoice (96)", "All Statuses", tbl, cpager("Showing 1 – 5 of 96 lines", ("1", "2", "3", "4", "5", "…", "20"), "5", center=True))
    line = card("Selected Line Detail", kv([("Client", "Mary Smith"), ("Service Date", "01 Sep 2026"), ("Service Name", "Cleaning"), ("Service Category", "Independence"),
                                            ("Service Amount", "$100.00"), ("Claim Reference", "CR-2026-04568"), ("SA Outcome", st("Normal", "")),
                                            ("Reconciliation Status", st("Reconciled", "")), ("Invoice Batch", "BATCH-001"), ("Invoice Status", st("Ready", ""))], k="140px"), hcls="plain")
    readiness = card("Invoice Readiness Checklist", ready_checklist(["Client contribution line is reconciled", "SA outcome is final (no pending items)",
                                                                     "Service date is within billing period", "Required client contribution amount &gt; $0",
                                                                     "No adjustments/amendments pending", "Client details and billing information confirmed",
                                                                     "Ready to include in next invoice batch"]) +
                     '<div class="mt">%s</div>' % callout("", "This line is ready to invoice.", "ok", "check-circle"), hcls="plain")
    batch = card("Batch Summary (Ready to Invoice)", kv([("Ready Line Items", "96"), ("Total Client Contribution", "$1,960.00"), ("Billing Period", "01 Sep 2026 – 30 Sep 2026"),
                                                         ("Invoice Method", "Client Contribution Invoice " + ic("info", "blue")), ("Invoice Batch", "BATCH-001"), ("Created Date", "-"),
                                                         ("Notes", "Ready to invoice after SA reconciliation.")], k="170px", cls="lines blue") +
                 '<div class="mt">%s</div>' % btn("Create Client Contribution Invoice", P["9.3"], kind="primary lg block"), hcls="plain")
    body = cc_top("ready") + listing + '<div class="mt"></div>' + g("1fr 1fr 1fr", line, readiness, batch)
    return page("Client Contribution — Ready to Invoice", "Client Contribution", body, "po_idf2")


def cc_invoiced():
    rows = [("CCINV-2026-009", "05 Sep 2026", "01 Aug 2026 – 31 Aug 2026", "6", "$120.00", "$120.00", "$0.00", "Paid"),
            ("CCINV-2026-008", "05 Aug 2026", "01 Jul 2026 – 31 Jul 2026", "5", "$100.00", "$60.00", "$40.00", "Partially Paid"),
            ("CCINV-2026-007", "06 Jul 2026", "01 Jun 2026 – 30 Jun 2026", "4", "$80.00", "$0.00", "$80.00", "Unpaid"),
            ("CCINV-2026-006", "05 Jun 2026", "01 May 2026 – 31 May 2026", "4", "$90.00", "$90.00", "$0.00", "Paid"),
            ("CCINV-2026-005", "06 May 2026", "01 Apr 2026 – 30 Apr 2026", "3", "$70.00", "$70.00", "$0.00", "Paid")]
    tbl = table(["Invoice No.", "Invoice Date", "Billing Period", "Line Items", "Invoice Amount", "Amount Paid", "Outstanding", "Status", "Actions"],
                [['<span class="blue">%s</span>' % r[0]] + list(r[1:7]) + [st(r[7]), view_btn()] for r in rows], "compact", check=True, sel=0)
    filt = '<div class="row wrap" style="align-items:flex-end;margin-bottom:10px">%s%s%s%s%s</div>' % (
        fld("Status", sel_("All Statuses", w="150px")), fld("Billing Period", sel_("All Periods", w="170px")), fld("Invoice Date From", date("01/01/2026", w="160px")),
        fld("To", date("30/09/2026", w="160px")), search_box("Search invoice no., notes...", "260px"))
    listing = card("Client Contribution Invoices", filt + cc_chips("Invoiced (22)") + '<div class="mt-s"></div>' + tbl +
                   cpager("Showing 1 – 5 of 22 invoices", ("1", "2", "3", "4", "5"), "5", label=True, center=True), hcls="plain")
    detail = card("Selected Invoice Detail", kv([("Invoice No.", "CCINV-2026-009 " + pill("Client Contribution", "blue")), ("Client", "Mary Smith"), ("Billing Period", "01 Aug 2026 – 31 Aug 2026"),
                                                 ("Issue Date", "05 Sep 2026"), ("Due Date", "20 Sep 2026 (15 days)"), ("Invoice Amount", "$120.00"), ("Amount Paid", "$120.00"),
                                                 ("Outstanding", "$0.00"), ("Payment Method", "Bank Transfer"), ("Status", st("Paid", "")), ("Notes", "Thank you for your payment.")], k="130px"), hcls="plain")
    lines = [("01 Aug 2026", "Cleaning", "Independence", "CR-2026-0421", "$70.00", "$20.00"), ("05 Aug 2026", "Nursing", "Clinical", "CR-2026-0422", "$120.00", "$30.00"),
             ("12 Aug 2026", "Personal Care", "Daily Living", "CR-2026-0423", "$50.00", "$20.00"), ("18 Aug 2026", "Cleaning", "Independence", "CR-2026-0424", "$70.00", "$20.00"),
             ("22 Aug 2026", "Nursing", "Clinical", "CR-2026-0425", "$60.00", "$15.00"), ("28 Aug 2026", "Allied Health", "Therapeutic Supports", "CR-2026-0426", "$90.00", "$15.00")]
    right = card(None, '<div class="row" style="justify-content:flex-end">%s%s%s</div>' % (
        btn("View Invoice PDF", None, icon="file", size="sm"), btn("Email Invoice", None, icon="mail", size="sm"), btn("View Payments", None, icon="list", size="sm")) +
        tabs([("Invoice Lines", "", None), ("Payments", "", None), ("Adjustments", "", P["9.4"]), ("Documents", "", P["12"]), ("Notes", "", P["11"])], "Invoice Lines", "sub") +
        '<div class="b ink">Invoice Line Items (6)</div>' +
        table(["Service Date", "Service Name", "Contribution Category", "Claim Ref", "Government Amount", "Client Contribution", "Invoice Status"],
              [list(r) + [st("Invoiced")] for r in lines], "compact") +
        '<div class="card green mt"><div class="card-b"><b class="ink">Payment Summary</b><div class="g mt-s" style="--cols:1fr 1fr 1fr 1.6fr">%s</div></div></div>' % "".join([
            '<div class="small">Invoice Amount<div class="b ink" style="font-size:18px">$120.00</div></div>',
            '<div class="small">Amount Paid<div class="b green" style="font-size:18px">$120.00</div></div>',
            '<div class="small">Outstanding<div class="b ink" style="font-size:18px">$0.00</div></div>',
            '<div class="small"><b>Payment Progress</b><div class="row mt-s">%s<b>100%%</b></div></div>' % progress(100, "var(--green)")]))
    body = cc_top("ready", period=False) + listing + '<div class="mt"></div>' + g("0.75fr 1.5fr", detail, right)
    return page("Client Contribution — Invoiced", "Client Contribution", body, "po_idf2")


def cc_adjustments():
    rows = [("02 Sep 2026", "Nursing", "Clinical", "$120.00", "CR-2026-04569", "ADJ-2026-0018", "$120.00", "$100.00", "$0.00", "$20.00", "+$20.00", "10 Sep 2026", "Reconciled", "Additional Invoice Required"),
            ("05 Sep 2026", "Personal Care", "Daily Living", "$90.00", "CR-2026-04615", "ADJ-2026-0019", "$80.00", "$90.00", "$10.00", "$0.00", "-$10.00", "11 Sep 2026", "Reconciled", "Contribution Reduction Required"),
            ("08 Sep 2026", "Cleaning", "Independence", "$100.00", "CR-2026-04572", "ADJ-2026-0020", "$100.00", "$80.00", "$0.00", "$20.00", "+$20.00", "12 Sep 2026", "Reconciled", "Additional Invoice Required"),
            ("12 Sep 2026", "Domestic Assistance", "Daily Living", "$90.00", "CR-2026-04601", "ADJ-2026-0021", "$90.00", "$90.00", "$0.00", "$0.00", "$0.00", "15 Sep 2026", "Reconciled", "No Invoice Required"),
            ("18 Sep 2026", "Transport", "Independence", "$60.00", "CR-2026-04620", "ADJ-2026-0022", "$60.00", "$40.00", "$0.00", "$20.00", "+$20.00", "20 Sep 2026", "Review", "Review Required")]
    tbl = table(["Service Date", "Service Name", "Category", "Service Amount", "Claim Ref", "Adjustment Ref", "Original SA Amount", "Adjusted SA Amount", "Previous Client Contribution",
                 "Revised Client Contribution", "Difference", "Adjustment Date", "Recon Status", "Invoice Impact", "Actions"],
                [list(r[:10]) + ["<b>%s</b>" % money(r[10]), r[11], st(r[12]), st(r[13], ""), view_btn()] for r in rows], "compact wraph tiny", check=True, sel=0)
    listing = cc_list("Client Contribution Lines", "Adjustments (8)", "All Statuses", tbl, cpager("Showing 1 – 5 of 8 adjustments (8 total)", ("1", "2"), "10", label=True, center=True),
                      "Search service, claim ref, adjustment ref...")
    detail = card("Adjustment Detail", kv([("Client", a("Mary Smith", P["1"], "lnk")), ("Service Date", "02 Sep 2026"), ("Service Name", "Nursing"), ("Category", "Clinical"),
                                           ("Service Amount", "$120.00"), ("Claim Reference", "CR-2026-04569"), ("Adjustment Reference", "ADJ-2026-0018"), ("Claim Status", st("Paid", "")),
                                           ("SA Outcome", st("Adjusted", "")), ("Previous Client Contribution", "$0.00"), ("Revised Client Contribution", "$20.00"),
                                           ("Difference", money("+$20.00")), ("Reconciliation Status", st("Reconciled", "")), ("Invoice Impact", st("Additional Invoice Required", ""))],
                                          k="180px", cls="blue"), hcls="plain")
    history = card("SA Adjustment History", table(["Date", "Event", "SA Amount", "Result"], [["02 Sep 2026", "Original claim SA outcome", "$120.00", st("Paid", "")],
                                                                                         ["10 Sep 2026", "SA adjustment", "$100.00", st("Adjusted", "")]], "compact wrap") +
                   '<div class="mt">%s</div>' % callout("", "Services Australia (SAH) advised a reduced approved amount for this service. The claims has been adjusted and the client contribution has increased accordingly."),
                   hcls="plain")
    impact = card("Contribution Impact", _impact([("Previous Client Contribution", "$0.00", False), ("Revised Client Contribution", "$20.00", False), ("Difference", "+$20.00", True)]) +
                  '<div class="mt">%s</div>' % callout("", "Client contribution increased by $20.00 due to an SA adjustment (reduced approved amount). An additional invoice is required.", "bad", "alert"),
                  hcls="plain")
    ready = card("Invoice Readiness", '<div class="card green"><div class="card-b">%s</div></div><div class="mt">%s</div>' % (
        ready_checklist(["Claim submitted", "SA outcome received", "Adjustment applied", "Entitlement known", "Hardship status known", "Contribution category known",
                         "Final contribution calculated", "Line reconciled"]), include_btn()), hcls="plain")
    body = cc_top(period=False) + listing + '<div class="mt"></div>' + g("1.25fr 1fr 1fr 1fr", detail, history, impact, ready)
    return page("Client Contribution — Adjustments", "Client Contribution", body, "po_idf", burger=True)


def cc_amendments():
    rows = [("04 Sep 2026", "Nursing", "Clinical", "$80.00", "CR-2026-04572", "$10.00", "$15.00", "+$5.00", "SA amendment<br>(out-of-period)", "Adjustment"),
            ("12 Sep 2026", "Cleaning", "Independence", "$120.00", "CR-2026-04588", "$0.00", "$20.00", "+$20.00", "SA amendment<br>(new service code)", "Adjustment"),
            ("18 Sep 2026", "Domestic Assistance", "Daily Living", "$90.00", "CR-2026-04601", "$20.00", "$5.00", "-$15.00", "SA amendment<br>(decrease by SA)", "Credit Required"),
            ("22 Sep 2026", "Personal Care", "Daily Living", "$100.00", "CR-2026-04615", "$25.00", "$35.00", "+$10.00", "SA amendment<br>(increase by SA)", "Adjustment"),
            ("25 Sep 2026", "Transport", "Independence", "$60.00", "CR-2026-04620", "$0.00", "$12.00", "+$12.00", "SA amendment<br>(new provider rate)", "Adjustment")]
    tbl = table(["Service Date", "Service Name", "Category", "Service Amount", "Claim Ref", "SA Outcome", "Original Client Contribution", "Revised Client Contribution", "Difference",
                 "Reason", "Recon Status", "Invoice Status", "Actions"],
                [list(r[:5]) + [st("Amendment"), r[5], r[6], "<b>%s</b>" % money(r[7]), '<span class="xs">%s</span>' % r[8], st("Reconciled"), st(r[9]), view_btn()] for r in rows],
                "compact wraph tiny", check=True, sel=1, checked="all")
    listing = cc_list("Client Contribution Lines", "Amendments (6)", "Amendments", tbl, cpager("Showing 1 – 5 of 6 amendment lines (6 total)", ("1", "2"), "10", label=True, center=True),
                      "Search service name, claim ref, notes...", "Date From")
    detail = card("Line Detail", g("1fr 1fr",
        kv([("Client", a("Mary Smith", P["1"], "lnk u")), ("Service Date", "12 Sep 2026"), ("Service Name", "Cleaning"), ("Category", "Independence"), ("Service Amount", "$120.00"),
            ("Claim Reference", "CR-2026-04588"), ("Claim Status", st("Paid", "")), ("SA Outcome", st("Amendment", "")), ("Original Client Contribution", "$0.00"),
            ("Revised Client Contribution", "$20.00"), ("Difference", money("+$20.00")), ("Recon Status", st("Reconciled", "")), ("Invoice Status", st("Adjustment", "")),
            ("Notes", "SA amendment (new service code)")], k="160px"),
        stack(_titled("Amount Breakdown", _impact([("Service Amount", "$120.00", False), ("Government Amount (SA)", "$90.00", False), ("Client Contribution (Revised)", "$20.00", False)])),
              _titled("Amendment Details", kv([("Amendment Date", "20 Sep 2026"), ("Amendment Type", "Provider Rate Update"), ("Reason", "New service code"),
                                               ("Reference", "SA-AM-784512"), ("Processed By", "System (SA)")], k="120px", cls="lines")))), hcls="plain")
    history = card("Amendment History", table(["Date", "Description", "Govt Amount", "Client Amount"], [["01 Sep 2026", "Original claim outcome", "$100.00", "$0.00"],
                                                                                                    ["12 Sep 2026", "SA amendment (new service code)", "$90.00", "$20.00"]], "compact wrap") +
                   '<div class="b ink mt">Contribution Change</div>' + _impact([("Previous Client Contribution", "$0.00", False), ("Revised Client Contribution", "$20.00", False), ("Difference", "+$20.00", True)]) +
                   '<div class="mt-s">%s</div>' % callout("", "Client contribution increased by $20.00 due to SA amendment. Additional invoice required.", "bad", "alert"), hcls="plain")
    ready = card("Invoice Readiness", callout("Amendment – Ready to Invoice", "Client contribution has increased by $20.00.", "warn", "alert") +
                 '<div class="mt-s">%s</div><div class="mt">%s</div>' % (ready_checklist(["Claim submitted", "SA outcome received", "Amendment applied", "Entitlement known",
                                                                                           "Hardship status known", "Contribution category known", "Final contribution calculated",
                                                                                           "Line reconciled"]), include_btn()), hcls="plain")
    body = cc_top() + listing + '<div class="mt"></div>' + g("1.6fr 1fr 0.9fr", detail, history, ready)
    return page("Client Contribution — Amendments", "Client Contribution", body, "po_idf2", burger=True)


def cc_gap():
    rows = [("02 Sep 2026", "Nursing", "Clinical", "$120.00", "CR-2026-04569", "$70.00", "$20.00", "$30.00", "Reclaim from SA", "Open"),
            ("05 Sep 2026", "Personal Care", "Daily Living", "$90.00", "CR-2026-04615", "$50.00", "$30.00", "$10.00", "Invoice Client", "Ready to Invoice"),
            ("08 Sep 2026", "Cleaning", "Independence", "$100.00", "CR-2026-04572", "$60.00", "$20.00", "$20.00", "Review Required", "Open"),
            ("12 Sep 2026", "Domestic Assistance", "Daily Living", "$90.00", "CR-2026-04601", "$50.00", "$20.00", "$20.00", "Reclaim from SA", "Queued for Reclaim"),
            ("15 Sep 2026", "Transport", "Independence", "$60.00", "CR-2026-04620", "$40.00", "$0.00", "$20.00", "Invoice Client", "Open"),
            ("18 Sep 2026", "Allied Health", "Clinical", "$120.00", "CR-2026-04648", "$90.00", "$10.00", "$20.00", "Review Required", "Open")]
    review_color = {"Open": "red", "Ready to Invoice": "green", "Queued for Reclaim": "blue"}
    tbl = table(["Service Date", "Service Name", "Category", "Service Amount", "Claim Ref", "Govt Amount", "Client Contribution", "Gap Amount", "Gap Outcome", "Review Status", "Actions"],
                [list(r[:8]) + [st(r[8]), pill(r[9], review_color[r[9]], cls="wide"), view_btn()] for r in rows], "compact", check=True, sel=0)
    listing = cc_list("Client Contribution Lines", "Gap / Review (6)", "All Statuses", tbl, cpager("Showing 1 – 6 of 6 gap/review lines", rows="10", label=True, center=True))
    detail = card("Gap / Review Detail", kv([("Client", a("Mary Smith", P["1"], "lnk")), ("Service Date", "02 Sep 2026"), ("Service Name", "Nursing"), ("Category", "Clinical"),
                                             ("Service Amount", "$120.00"), ("Claim Reference", "CR-2026-04569"), ("Claim Status", st("Paid", "")), ("Final SA Amount", "$70.00"),
                                             ("Final Client Contribution", "$20.00"), ('<b class="red">Unresolved Gap Amount</b>', '<b class="red">$30.00</b>'),
                                             ("Recommended Outcome", st("Reclaim from SA", "")),
                                             ("Notes", '<div class="callout" style="color:#334155">SA paid less than expected based on funding rules. Reclaim the $30.00 gap from SA.</div>')],
                                            k="160px", cls="blue"), hcls="plain")
    path = card("Resolution Path", callout("", "This gap occurred after SA reconciliation. The SA amount is lower than the expected amount for this service. The gap should be reclaimed from SA.") +
                '<ul class="tl mt">%s</ul>' % "".join('<li>%s<div><b>%s</b><small>%s</small></div></li>' % (
                    ib("check", "green") if s == "done" else ('<span class="ib">%d</span>' % n if s == "cur" else '<span class="ib gray">%d</span>' % n), t, sub)
                    for n, s, t, sub in [(1, "done", "Service delivered and claimed to SA", "Claim ref: CR-2026-04569"), (2, "done", "SA reconciliation completed", "Final SA amount: $70.00"),
                                         (3, "cur", "Gap identified", "Unresolved gap: $30.00"), (4, "todo", "Add to SA reclaim queue", "Create a reclaim request for $30.00"),
                                         (5, "todo", "Track outcome", "Update status when reclaim is processed")]), hcls="plain")
    outcome = card("Outcome Summary", table(["Description", "Amount"], [["Service Amount", "$120.00"], ["Expected SA Amount", "$100.00"], ["Final SA Amount", "$70.00"],
                                                                        ["Client Contribution", "$20.00"], ['<b class="red">Unresolved Gap Amount</b>', '<b class="red">$30.00</b>']], "compact") +
                   '<div class="mt">%s</div>' % callout("", "The SA amount is $30.00 lower than expected. Recommend to reclaim $30.00 from SA based on funding rules.", "bad", "alert"),
                   hcls="plain")
    nxt = card("Next Action", checklist([("done", "Gap identified"), ("done", "Recommended outcome determined"), ("empty", "Add to SA reclaim queue"),
                                         ("empty", "Include in next SA reclaim batch"), ("empty", "Track reclamation outcome"), ("empty", "Update status when resolved")], "plain") +
               '<div class="mt">%s</div>' % btn("Add to Reclaim Queue", None, kind="primary lg block", msg="Added to the SA reclaim queue (prototype)"), hcls="plain")
    body = cc_top(period=False) + listing + '<div class="mt"></div>' + g("1.2fr 1fr 1fr 0.9fr", detail, path, outcome, nxt)
    return page("Client Contribution — Gap / Review", "Client Contribution", body, "po_idf", burger=True)


# ---------------------------------------------------------------------------
# Representatives & Consent, Internal Notes, Documents, Care Team, Statements
# ---------------------------------------------------------------------------
def representatives():
    head = ('<div class="banner">%s<div><h2>Prepared Representatives &amp; Consent %s</h2><p>Manage authorised representatives, consent permissions and relevant documentation for this client.</p></div><div class="acts">%s%s</div></div>' % (
        ib("file", "soft", "lg"), ic("info", "blue"), btn("Generate Consent Form", None, icon="file"),
        menu_btn("Add Record", [("users", "Authorised representative", None), ("phone", "Emergency contact", None), ("file", "Supporting document", None), ("shield", "Review record", None)],
                 kind="primary", icon="plus")))
    reps = card("Authorised Representatives", table(["Name", "Relationship", "Phone", "Email", "Authority Type", "Authority Scope", "Verification Status", "Start Date", "Expiry Date", "Actions"], [
        ["<b>%s</b>" % n, r, p, e, pill(at, c), sc, st(v), sd_, ed, view_btn()] for n, r, p, e, at, c, sc, v, sd_, ed in [
            ("Robert Smith", "Son", "0412 345 678", "robert.smith@email.com", "Enduring Guardian", "blue", "Full Authority", "Verified", "10/05/2024", "-"),
            ("Linda Green", "Daughter", "0423 456 789", "linda.green@email.com", "Power of Attorney", "purple", "Financial Only", "Pending", "01/08/2024", "01/08/2027"),
            ("Ahmed Khan", "Friend", "0401 234 567", "ahmed.khan@email.com", "Nominated Representative", "blue", "Service &amp; Communication", "Verified", "15/02/2025", "15/02/2027")]], "compact"),
        acts=btn("Add Authorised Representative", None, icon="plus", size="sm"), hcls="", bcls="flush")
    emergency = card("Emergency Contacts", table(["Name", "Relationship", "Phone", "Email", "Primary", "Actions"], [
        ["<b>%s</b>" % n, r, p, e, st(pr), view_btn()] for n, r, p, e, pr in [("Robert Smith", "Son", "0412 345 678", "robert.smith@email.com", "Yes"),
                                                                             ("Linda Green", "Daughter", "0423 456 789", "linda.green@email.com", "No"),
                                                                             ("Sarah Wong", "Neighbour", "0409 876 543", "sarah.wong@email.com", "No")]], "compact"),
        icon="user", color="green", acts=btn("Add Emergency Contact", None, icon="plus", size="sm"), cls="", bcls="flush")
    consent = card("Consent Permissions", table(["Consent Area", "Client Consent", "Details / Conditions", "Last Updated", "Updated By"], [
        [ca, st(cc, ""), d, lu, ub] for ca, cc, d, lu, ub in [("Service Delivery", "Yes", "Care team can deliver services", "10/05/2024", "John Smith"),
                                                              ("Medical Information", "Yes", "Share with care team and GP", "10/05/2024", "John Smith"),
                                                              ("Funding &amp; Govt. Records", "Yes", "Access SA/NDIS information", "15/02/2025", "Song Doan"),
                                                              ("Billing &amp; Invoicing", "Yes", "Send invoices to representative", "01/08/2024", "John Smith"),
                                                              ("Communication", "Yes", "Email, SMS and phone", "10/05/2024", "John Smith"),
                                                              ("Marketing &amp; Research", "No", "Do not contact for marketing", "10/05/2024", "John Smith")]], "compact"),
        icon="file", color="red", acts=btn("Edit Consent", None, icon="pencil", size="sm"), bcls="flush")
    docs = card("Supporting Documents", table(["Document Name", "Document Type", "Uploaded Date", "Expiry Date", "Status", "Actions"], [
        [n, t, u, e, st(s), view_btn(P["12"])] for n, t, u, e, s in [("Enduring Guardian Form", "Legal Authority", "10/05/2024", "-", "Verified"),
                                                                    ("Power of Attorney", "Legal Authority", "01/08/2024", "01/08/2027", "Pending"),
                                                                    ("Nominated Rep Form", "Nomination Form", "15/02/2025", "15/02/2027", "Verified"),
                                                                    ("ID – Robert Smith", "Identity Document", "10/05/2024", "10/05/2034", "Verified")]], "compact"),
        icon="file", acts=btn("Add Document", P["12"], icon="plus", size="sm"), bcls="flush")
    review = card("Authority Verification &amp; Review", table(["Review Date", "Review Type", "Reviewed By", "Outcome", "Next Review Date", "Notes", "Actions"], [
        [d, t, b_, st(o), n, notes_, view_btn()] for d, t, b_, o, n, notes_ in [("15/02/2025", "Document Check", "Song Doan", "Compliant", "15/02/2027", "All documents valid"),
                                                                               ("01/08/2024", "Document Check", "John Smith", "Pending", "01/08/2027", "Awaiting certified copy"),
                                                                               ("10/05/2024", "Initial Setup", "John Smith", "Compliant", "10/05/2026", "Guardian verified")]], "compact"),
        icon="file", color="purple", acts=btn("Add Review Record", None, icon="plus", size="sm"), bcls="flush")
    history = card("Consent History", table(["Date", "Action", "Consent Area", "Details", "Updated By"], [
        ["15/02/2025", "Updated", "Funding &amp; Govt. Records", "Added consent to access Services Australia information.", "Song Doan"],
        ["01/08/2024", "Granted", "Billing &amp; Invoicing", "Consent granted to send invoices to Linda Green.", "John Smith"],
        ["10/05/2024", "Granted", "Service Delivery, Medical Information, Communication", "Initial consent recorded at client onboarding.", "John Smith"],
        ["10/05/2024", '<span class="red">Declined</span>', "Marketing &amp; Research", "Client declined marketing contact.", "John Smith"]], "compact"),
        icon="clock", acts=btn("View Full History", None, size="sm"), bcls="flush")
    body = head + reps + '<div class="mt"></div>' + g("1fr 1.15fr", stack(emergency, docs), stack(consent, review)) + '<div class="mt"></div>' + history
    return page("Prepared Representatives & Consent", "Prepared Representatives & Consent", body, "rep", burger=True)


NOTES = [("JS", "John Smith", "Care Manager", "12 Oct 2024 3:20pm", ("Client Preference", "pink"), "Client prefers morning appointments",
          "Mary is more comfortable with morning visits. Avoid scheduling afternoon appointments where possible."),
         ("SP", "Sarah Patel", "Support Worker", "8 Oct 2024 11:05am", ("Care Information", "blue"), "Discussed transport options",
          "Client is interested in community transport for social activities. Follow up in next care review."),
         ("SD", "Song Doan", "Finance Manager", "2 Oct 2024 9:40am", ("Funding", "green"), "Direct Debit mandate active",
          "Direct Debit authority confirmed with the payment provider. Next collection on 28 Oct 2024.")]


def internal_notes_copy(nav):
    """Client 11.png is byte-identical to the Enquiries "Internal Notes — add note" mockup (Jordan Lee, ENQ-2026-0048),
    so render that screen as drawn, with the enquiry sidebar the image shows."""
    import pages_jordan as J
    html_ = J.notes_page(nav, "add")
    start = html_.index('<aside class="sidebar">')
    end = html_.index("</aside>", start) + len("</aside>")
    return html_[:start] + sidebar_v("enq", "Enquiries") + html_[end:]


def internal_notes():
    head = card("Internal Notes", "", icon="file", sub="Add and manage internal notes for this client. Notes are visible to internal staff only.", bcls="flush")
    filt = '<div class="row wrap">%s%s%s%s<span class="sp"></span><span class="small">Sort by</span>%s</div>' % (
        search_box("Search notes...", "240px"), sel_("All Categories", w="140px"), sel_("All Staff", w="130px"), sel_("All Dates", w="130px"), sel_("Date (Newest)", w="160px"))
    notes = "".join(
        '<div class="card"><div class="card-b g" style="--cols:200px 1fr auto"><div class="row">%s<div><b class="ink">%s</b><div class="muted small">%s</div></div></div>'
        '<div><div class="row" style="gap:24px"><span class="muted">%s</span>%s<span class="muted small">%s Internal only</span></div>'
        '<div class="b blue mt-s">%s</div><div class="blue small mt-s">%s</div></div><div>%s</div></div></div>' % (
            av(ini), name, role, when, pill(cat, color, cls="round"), ic("lock"), title, body_, btn("", None, icon="more", size="sm"))
        for ini, name, role, when, (cat, color), title, body_ in NOTES)
    cats = card("Note Categories", "".join(
        '<div class="row" style="padding:4px 0"><span class="dot" style="width:12px;height:12px;background:%s"></span><span class="blue small">%s</span><span class="sp"></span><span class="pill blue round">%d</span></div>' % c
        for c in [("#c026d3", "Client Preference", 1), ("#2563eb", "Care Information", 1), ("#16a34a", "Funding", 1), ("#dc2626", "Risk / Compliance", 0),
                  ("#eab308", "Handover", 0), ("#0891b2", "Assessment", 0), ("#64748b", "General", 0)]), icon="file")
    add_form = card("Add internal note", fld("Note Category", sel_("Select category", ph=True), req=True) + '<div class="mt-s"></div>' +
                    fld("Note", ta("", "Write an internal note..."), req=True) + '<div class="mt-s"></div>' +
                    callout("", "This note is for internal use only and will not be visible to the client or representatives.", "", "lock") +
                    '<div class="g tight mt" style="--cols:1fr 1fr">%s%s</div>' % (btn("Cancel", P["11"], kind="block"), btn("Save note", P["11"], kind="primary block")),
                    icon="file", acts='<a href="%s" class="ink">%s</a>' % (L(P["11"]), ic("x")))
    body = g("minmax(0,1fr) 310px", stack(head, filt, notes, '<div class="lnk small">Showing 3 of 3 notes</div>'),
             stack(btn("Add internal note", None, kind="primary lg block", icon="plus"), cats, add_form))
    return page("Internal Notes", "Internal Notes", body)


def documents():
    head = ('<div class="banner">%s<div><h2>Client Documents</h2><p>Manage and view all documents related to this client. Upload, verify and track important documents.</p></div><div class="acts">%s%s%s</div></div>' % (
        ib("file", "soft", "lg"), btn("Upload Document", None, kind="primary", icon="plus"), btn("Request Document", None, icon="file"),
        menu_btn("More Actions", [("download", "Download all", None), ("folder", "Manage categories", None)])))
    cards = scards(scard("file", "blue", "Total Documents", "12", "All documents in this client record"),
                   scard("check", "green", "Verified Documents", "7", "58% of total documents"),
                   scard("clock", "orange", "Pending Review", '<span class="orange">2</span>', "Awaiting verification"),
                   scard("warn", "red", "Expiring Soon", '<span class="red">1</span>', "Documents expiring in 30 days"))
    filt = '<div class="row wrap" style="padding:10px 12px">%s%s%s%s%s</div>' % (
        search_box("Search documents by name, category or keyword...", "420px"), sel_("All Categories", w="170px"), sel_("All Statuses", w="170px"),
        sel_("All Related Records", w="180px"), inp("", "Start date  →  End date", icon="calendar", w="230px"))
    docs = [("Service Agreement - Mary Smith.pdf", "Service Agreement", "Client", None, "10/05/2024", "10/05/2027", "Verified", "John Smith"),
            ("Support at Home Care Plan.pdf", "Care Plan", "Care Plan", P["4"], "01/08/2024", "01/08/2025", "Verified", "John Smith"),
            ("Client Consent Form.pdf", "Consent", "Client", None, "10/05/2024", "10/05/2026", "Verified", "Song Doan"),
            ("Representative Authority Form.docx", "Representative", "Representative", P["10"], "15/02/2025", "15/02/2027", "Pending Review", "–"),
            ("ID Verification - Passport.pdf", "Identity Document", "Client", None, "10/05/2024", "10/05/2034", "Verified", "John Smith"),
            ("SAH Funding Notice.pdf", "Funding &amp; Budgets", "Funding", P["6.1"], "01/08/2024", "01/08/2027", "Expiring Soon", "Song Doan"),
            ("Medical Report - Dr Brown.pdf", "Medical Information", "Client", None, "15/02/2025", "15/02/2026", "Pending Review", "–"),
            ("Invoice Support Documents.zip", "Invoicing", "Invoices", P["7"], "10/05/2024", "–", "Archived", "John Smith")]
    tbl = table(["Document Name", "Category", "Related To", "Uploaded Date " + ic("arrow-d"), "Expiry Date", "Status", "Verified By", "Actions"], [
        [doc_link(n), c, a(r, t, "lnk") if t else r, u, e, st(s), v, view_btn()] for n, c, r, t, u, e, s, v in docs], "compact")
    listing = card(None, filt + tbl, bcls="flush")
    uploads = card("Recent Uploads", table(["File Name", "Uploaded Date", "Uploaded By", "Status"], [
        [n, d, b_, st(s)] for n, d, b_, s in [("Medical Report - Dr Brown.pdf", "15/02/2025", "Song Doan", "Pending Review"), ("Representative Authority Form.docx", "15/02/2025", "John Smith", "Pending Review"),
                                             ("SAH Funding Notice.pdf", "01/08/2024", "Song Doan", "Expiring Soon"), ("Support at Home Care Plan.pdf", "01/08/2024", "John Smith", "Verified"),
                                             ("Service Agreement - Mary Smith.pdf", "10/05/2024", "John Smith", "Verified")]], "compact tight"),
        icon="file", acts=btn("View All", None, size="xs"), bcls="flush")
    expiry = card("Expiry Alerts", table(["Document Name", "Expiry Date", "Days Left"], [
        [n, d, pill(dl, c)] for n, d, dl, c in [("SAH Funding Notice.pdf", "01/08/2027", "24 days", "red"), ("Medical Report - Dr Brown.pdf", "15/02/2026", "92 days", "orange"),
                                                ("Client Consent Form.pdf", "10/05/2026", "180 days", "blue"), ("Support at Home Care Plan.pdf", "01/08/2025", "243 days", "blue")]], "compact"),
        icon="clock", color="red", acts=btn("View All", None, size="xs"), cls="", bcls="flush")
    requests = card("Document Requests", table(["Document Name", "Status", "Requested Date"], [
        [n, st(s), "–"] for n, s in [("Proof of Address", "Not Requested"), ("Medicare Card Copy", "Not Requested"), ("Bank Account Details", "Missing"),
                                     ("Immunisation Record", "Not Requested"), ("NDIS Plan (if applicable)", "Not Required")]], "compact"),
        icon="file", color="purple", acts=btn("Request Document", None, icon="plus", size="xs"), bcls="flush")
    body = head + cards + listing + '<div class="mt"></div>' + g("1fr 1fr 1fr", uploads, expiry, requests)
    return page("Documents", "Documents", body, "docs", burger=True, help_text="View our guide or contact support.")


def care_team():
    head = ('<div class="banner">%s<div><h2>Care Team</h2><p>Manage the people and organisations involved in this client\'s care and service delivery.</p></div><div class="acts">%s%s</div></div>' % (
        ib("users", "soft", "lg"), btn("Manage assignments", None, icon="settings"),
        menu_btn("Add Team Member", [("user", "Care partner", None), ("users", "Support worker", None), ("building", "External provider", M2_CA)], kind="primary", icon="plus")))
    cards = scards(scard("user", "blue", "Care Manager", "1", "Primary care manager"), scard("users", "green", "Care Partners", "2", "Coordinating services"),
                   scard("users", "purple", "Support Workers", "4", "Active assignments"), scard("user", "orange", "External Providers", "3", "Allied health &amp; suppliers"),
                   scard("check", "green", "Team Status", '<span class="green">Active</span>', "Care team up to date"))

    def person(ini, name, color="blue"):
        return '<span class="row">%s<a class="lnk b" href="#">%s</a></span>' % (av(ini, "sm " + color), name)
    cm = card("Care Manager", table(["Name", "Role", "Phone", "Email", "Start Date", "Status", "Primary", ""], [
        [person("JS", "John Smith", "slate"), "Care Manager<small>Support at Home (SAH)</small>", "0412 345 678", "john.smith@atsprocare.com.au", "01/07/2026", st("Active"), st("Yes"), view_btn()]],
        "compact"), icon="user", bcls="flush", hcls="h-blue")
    cp = card("Care Partners", table(["Name", "Role", "Phone", "Email", "Start Date", "Status", "Notes", "Actions"], [
        [person("LB", "Linda Brown", "blue"), "Care Partner<small>Daily living services</small>", "0423 456 789", "linda.brown@atsprocare.com.au", "01/07/2026", st("Active"),
         "Primary care partner. Coordinates services and suppliers.", view_btn()],
        [person("SL", "Sarah Lee", "slate"), "Care Partner (Backup)<small>Leave cover</small>", "0409 876 543", "sarah.lee@atsprocare.com.au", "15/08/2026", st("Active"), "Backup care partner.", view_btn()]],
        "compact"), icon="user", color="green", hcls="h-green", acts=btn("Add Care Partner", None, icon="plus", size="sm"), bcls="flush")
    sw = card("Support Workers", table(["Name", "Role", "Service Category", "Service Name", "Phone", "Start Date", "Status", "Roster", "Actions"], [
        [person(i, n, "slate"), "Support Worker", c, s, p, d, st(stt), a("View Roster", None, "lnk"), view_btn()] for i, n, c, s, p, d, stt in [
            ("SP", "Sarah Patel", "Personal Care", "Morning Personal Care", "0411 111 111", "01/09/2026", "Active"),
            ("TN", "Tom Nguyen", "Domestic Assistance", "Household Cleaning", "0422 222 222", "01/09/2026", "Active"),
            ("EC", "Emily Carter", "Transport", "Community Access", "0433 333 333", "05/09/2026", "Active"),
            ("MC", "Michael Chen", "Meal Preparation", "Meal Preparation", "0444 444 444", "10/09/2026", "On Leave")]], "compact"),
        icon="users", color="purple", hcls="h-purple", acts=btn("Add Support Worker", None, icon="plus", size="sm"), bcls="flush")
    ext = card("External Providers", table(["Organisation / Provider", "Role", "Service Category", "Service Name", "Phone", "Start Date", "Status", "Agreement", "Actions"], [
        ['<span class="row">%s%s</span>' % (av(i, "sm slate"), a(n, M2_CA, "lnk b")), r, c, s, p, d, st("Active"), a(ag, M2_CA, "lnk"), view_btn(M2_CA)] for i, n, r, c, s, p, d, ag in [
            ("MW", "Move Well Physio", "Allied Health Provider", "Allied Health", "Physiotherapy", "02 9000 1234", "01/09/2026", "AGR-0012"),
            ("BH", "Bright Health Pty Ltd", "Allied Health Provider", "Allied Health", "Occupational Therapy", "02 9000 5678", "15/09/2026", "AGR-0013"),
            ("CP", "City Pharmacy", "Supplier", "Consumables", "Continence Products", "02 9000 9012", "01/08/2026", "AGR-0008")]], "compact"),
        icon="user", color="orange", hcls="h-orange", acts=btn("Add External Provider", None, icon="plus", size="sm"), bcls="flush")
    history = card("Team Assignment History", table(["Date", "Action", "Person / Organisation", "Role", "Details", "Updated By"], [
        ["10/10/2026", "Updated", "Michael Chen", "Support Worker", "Status changed to On Leave (20/10/2026 – 03/11/2026)", "John Smith"],
        ["01/09/2026", "Added", "Move Well Physio", "External Provider", "Assigned physiotherapy services", "John Smith"],
        ["15/08/2026", "Added", "Sarah Lee", "Care Partner", "Added as backup care partner", "John Smith"]], "compact"),
        icon="history", hcls="h-blue", acts=btn("View Full History", None, size="sm"), bcls="flush")
    body = head + cards + stack(cm, cp, sw, ext, history)
    return page("Care Team", "Care Team", body, "team", burger=True)


def statements():
    cards = scards(scard("file", "blue", "Latest Statement", "Sep 2026", '<span class="blue">ST-2026-09 (Reissued)</span>'),
                   scard("dollar", "green", "Total Invoiced (Sep 2026)", "$6,500.00", "12 service items", P["7"]),
                   scard("dollar", "orange", "Client Contribution", "$1,420.00", "21.8% of total", P["9.3"]),
                   scard("file", "purple", "Government Paid", "$4,200.00", "64.6% of total"),
                   scard("clock", "gray", "Outstanding", "$880.00", "13.6% of total"))
    filt = card(None, '<div class="row wrap" style="align-items:flex-end">%s%s%s%s<span class="sp"></span>%s%s</div>' % (
        fsel("Program", "All Programs", "160px"), fsel("Year", "2026", "120px"), fsel("Statement Period", "All Periods", "170px"), fsel("Status", "All Statuses", "160px"),
        search_box("Search statement no. or period...", "300px"), btn("Create Statement", None, kind="primary", icon="plus")))
    rows = [("ST-2026-09", "1 Sep 2026 – 30 Sep 2026", "30 Sep 2026", "V2", "$6,500.00", "$1,420.00", "$4,200.00", "$880.00", "Reissued"),
            ("ST-2026-08", "1 Aug 2026 – 31 Aug 2026", "31 Aug 2026", "V1", "$7,200.00", "$1,560.00", "$4,920.00", "$720.00", "Issued"),
            ("ST-2026-07", "1 Jul 2026 – 31 Jul 2026", "31 Jul 2026", "V1", "$5,800.00", "$1,300.00", "$3,900.00", "$600.00", "Issued"),
            ("ST-2026-06", "1 Jun 2026 – 30 Jun 2026", "30 Jun 2026", "V1", "$6,100.00", "$1,350.00", "$4,050.00", "$700.00", "Issued"),
            ("ST-2026-05", "1 May 2026 – 31 May 2026", "31 May 2026", "V1", "$6,300.00", "$1,380.00", "$4,300.00", "$620.00", "Issued"),
            ("ST-2026-04", "1 Apr 2026 – 30 Apr 2026", "30 Apr 2026", "V1", "$6,000.00", "$1,310.00", "$4,100.00", "$590.00", "Issued")]
    tbl = table(["Statement No.", "Period", "Issue Date", "Version", "Program", "Total Invoiced (Inc. GST)", "Client Contribution", "Government Paid", "Outstanding", "Status", "Actions"], [
        ['<b class="blue">%s</b>' % r[0], r[1], r[2], "<b>%s</b>" % r[3], "SAH", "<b>%s</b>" % r[4], r[5], r[6], '<span class="red">%s</span>' % r[7], st(r[8]), ic("more-v", "blue")] for r in rows],
        "compact", check=True, sel=0)
    listing = card("Statements (6)", tbl + cpager("Showing 1 – 6 of 6 statements", rows="10"), hcls="plain", bcls="flush")
    sub = tabs([("Summary", "", None), ("Service / Transaction Lines", "", P["7.1"]), ("Funding Summary", "", P["6.1"]), ("Client Contribution", "", P["9.3"]),
                ("Adjustments", "", P["7.2"]), ("Amendments", "", P["7.3"]), ("Related Invoices (12)", "", P["7"]), ("Payments (8)", "", None),
                ("Documents (3)", "", P["12"]), ("Version History", "", None)], "Summary", "sub")
    summary = card("Statement Summary", kv([("Statement No.", "ST-2026-09"), ("Period", "1 Sep 2026 – 30 Sep 2026"), ("Issue Date", "30 Sep 2026"), ("Version", "V2 (Reissued)"),
                                            ("Program", "Support at Home (SAH)"), ("Status", st("Reissued", "")), ("Notes", "Includes adjustments")], k="130px", cls="blue"), hcls="plain")
    amounts = card("Amount Summary (Inc. GST)", _impact([("Total Invoiced", "$6,500.00", False), ("Client Contribution", '<span class="red">$1,420.00</span>', False),
                                                         ("Government Paid", '<span class="green">$4,200.00</span>', False), ("Outstanding", '<span class="red">$880.00</span>', False),
                                                         ('<span style="font-size:15px">Total</span>', '<span style="font-size:15px">$6,500.00</span>', True)]), hcls="plain", cls="tint")
    quick = card("Quick Actions", "".join('<div class="mt-s">%s</div>' % btn(l_, t, icon=i, kind="block") for i, l_, t in [
        ("file", "View Statement (PDF)", None), ("file", "Download Statement (Excel)", None), ("send", "Send to Client", None), ("bars", "View in Finance Report", P["7"])]), hcls="plain")
    detail = '<section class="card" style="border-left:3px solid var(--primary)"><div class="card-b"><div class="row">%s<div><div class="row"><b class="ink" style="font-size:22px">ST-2026-09</b>%s</div><div class="small blue">1 Sep 2026 – 30 Sep 2026 &nbsp;|&nbsp; Issued: 30 Sep 2026 &nbsp;|&nbsp; Version: V2</div></div><span class="sp"></span>%s%s%s%s</div><div class="mt">%s</div>%s</div></section>' % (
        ib("file", "", "lg"), st("Reissued", ""), btn("View Statement (PDF)", None, icon="file", size="sm"), btn("Download (Excel)", None, icon="download", size="sm"),
        btn("Send to Client", None, icon="send", size="sm"), btn("", None, icon="more-v", size="sm"), sub, g("1fr 1fr 0.8fr", summary, amounts, quick))
    body = cards + filt + '<div class="mt"></div>' + listing + '<div class="mt"></div>' + detail
    return page("Statements", "Statements", body, "stmt")


# ---------------------------------------------------------------------------
# Quick Interaction drawer (on the overview layout these two mockups use)
# ---------------------------------------------------------------------------
QI_TABS = [("Overview", P["1"]), ("Care Plan", P["4"]), ("Services", P["5"]), ("Funding &amp; Budgets", P["6.1"]), ("Documents", P["12"]),
           ("Notes", P["11"]), ("Contacts", P["10"]), ("History", None)]
QI_META = [("Client ID", "CL-000123"), ("NDIS / Participant No.", "4301 5678 9012"), ("Date of Birth", "14 Mar 1948 (76)"),
           ("Program", "Support at Home (SAH)"), ("Primary Care Manager", "John Smith"), ("Location", "Sydney, NSW")]


def qi_overview():
    cards = scards(scard("user", "green", "Overall Status", '<span class="green">Active</span>', "Receiving services"),
                   scard("calendar", "blue", "Next Service", "17 Oct 2024", "Home Care Visit"),
                   scard("dollar", "green", "Total Budget (SAH)", "$12,350", "Annual budget", P["6.1"]),
                   scard("bars", "purple", "Spent to Date", "$4,280", "35% of budget"),
                   scard("pie", "blue", "Remaining Budget", "$8,070", "65% remaining"))
    details = card("Client Details", kv([("Full Name", "Mary Smith"), ("Also Known As", "Mary"), ("Date of Birth", "14 Mar 1948 (76)"), ("Gender", "Female"),
                                         ("Phone", '<span class="blue">0412 345 678</span>'), ("Email", '<span class="blue">mary.smith@email.com</span>'),
                                         ("Address", "12 Joyce Street<br>Sydney NSW 2000"), ("Cultural Background", "Australian"), ("Language", "English"),
                                         ("Emergency Contact", "John Smith (Son)<br>0411 222 333")], k="130px", cls="lines"), acts=_edit(P["2"]), hcls="plain")
    care = card("Care &amp; Support", kv([("Program", '<span class="blue">Support at Home (SAH)</span>'), ("Care Manager", "John Smith"),
                                         ("Care Partner", a("Bright Care Services", M2_CA, "lnk")),
                                         ("Support Needs", " ".join(pill(t, "gray") for t in ["Personal Care", "Domestic Support", "Transport"])),
                                         ("Goals", "Maintain independence at home"), ("Next Review", "20 Nov 2024"), ("Service Region", "Sydney"),
                                         ("Notes", "Prefers morning appointments.")], k="120px", cls="lines"), acts=_edit(P["4"]), hcls="plain")
    funding = card("Funding Summary", kv([("Annual Budget", "<b>$12,350</b>"), ("Spent to Date", "<b>$4,280</b>"), ("Remaining Budget", "<b>$8,070</b>"),
                                          ("% Used", '<span class="row"><span class="green small b">35%%</span>%s</span>' % progress(35, "var(--green)"))], k="130px") +
                   '<div class="right mt">%s</div>' % a("View Funding Details " + ic("arrow-r"), P["6.1"], "lnk small b"), hcls="plain")
    recent = card("Recent Interactions", '<ul class="tl">%s</ul>' % "".join(
        '<li>%s<div><b class="blue">%s</b><small>%s</small><small>%s</small></div><span class="xs muted nowrap">%s</span></li>' % (ib(i, c), t, s, who, d)
        for i, c, t, s, who, d in [("chat", "", "Care Management", "Discussed service changes and funding.", "John Smith", "14 Oct 2024"),
                                   ("home", "green", "Home Visit", "Completed home care visit.", "Sarah Patel", "10 Oct 2024"),
                                   ("phone", "orange", "Phone Call", "Client requested additional transport.", "Linda Brown", "3 Oct 2024")]),
        acts=btn("View All", None, size="xs"), hcls="plain")
    return cards + g("1fr 1fr 1fr", details, care, stack(funding, recent))


def qi_shell(title, drawer, timer, extra_js=""):
    left = header(QI_META) + tab_row(TABSETS["qi"], "Overview") + qi_overview()
    content = '<div class="drawer-layout"><div class="page">%s</div><aside class="drawer">%s</aside></div>' % (left, drawer)
    return app(title, content, "sd", "Clients", timer, extra_js=extra_js)


def drawer_head(title, sub, close):
    return ('<div class="row"><h2>%s</h2><span class="sp"></span><a class="ink" href="%s">%s</a></div><p class="small muted" style="margin:2px 0 14px">%s</p>' % (
        title, L(close), ic("x"), sub))


def quick_interaction():
    tiles = [("heart", "blue", "Service / Care", True), ("dollar", "green", "Funding / Budget", False), ("file", "t-purple", "Statement / Invoice", False),
             ("card", "orange", "Client Contribution / Payment", False), ("calendar", "blue", "Scheduling / Roster", False), ("users", "t-purple", "Assessment / Review", False),
             ("link", "t-teal", "Coordination / Referral", False), ("file", "t-gray", "Documents / Consent", False), ("more", "t-gray", "General / Other", False)]
    t = "".join('<span class="tile %s"><span class="%s">%s</span>%s</span>' % ("on" if on else "", c, ic(i), l_) for i, c, l_, on in tiles)
    finish = '<a id="qi-finish" class="btn primary lg block" href="%s" data-billable="%s"><span>Finish Interaction</span>%s</a>' % (L(P["1"]), L(QI2), ic("arrow-r"))
    drawer = (drawer_head("Quick Interaction", "Record a client interaction. You can add additional details later.", P["1"]) +
              stack(fld("Client", inp("Mary Smith (CL-000123)", icon="user", ro=True), h=True, lw="110px"),
                    fld("Interaction Type", sel_("Phone Call", icon="phone"), req=True, h=True, lw="110px"),
                    '<div><div class="b ink" style="margin-bottom:8px">What is this interaction about? <span class="req" style="color:var(--red)">*</span></div><div class="tiles">%s</div></div>' % t,
                    fld("Note", ta("", "Add a note about this interaction...", "0/1000", "90px"), opt=True),
                    '<div><div class="row"><b class="ink">Billable Service?</b><span class="toggle" id="qi-billable" title="Toggle billable service"></span></div>'
                    '<div class="xs muted mt-s">If enabled, you&#39;ll be taken to the billable service details screen after finishing this interaction.</div></div>') +
              '<div class="g" style="--cols:1fr 1.3fr;margin-top:auto;padding-top:16px">%s%s</div>' % ('<div class="gc">%s</div>' % btn("Save", P["1"], size="lg", kind="block"), '<div class="gc">%s</div>' % finish))
    js = ('<script>(function () { var f = document.getElementById("qi-finish"); f.addEventListener("click", function (e) {'
          ' if (document.getElementById("qi-billable").classList.contains("on")) { e.preventDefault(); location.href = f.getAttribute("data-billable"); } }); })();</script>')
    return qi_shell("Mary Smith — Quick Interaction", drawer, True, js)


def billable_service():
    durations = "".join('<span class="%s" data-min="%d">%d min</span>' % ("on" if m == 15 else "", m, m) for m in (15, 30, 45, 60))
    drawer = (drawer_head("Billable Service Details", "Review and confirm the billable details for this interaction.", P["1"]) +
              '<div class="card tint"><div class="card-b">%s</div></div>' % kv([("Client", '<span class="row">%s Mary Smith (CL-000123)</span>' % ic("user")),
                                                                                 ("Interaction Type", '<span class="row">%s Phone Call</span>' % ic("phone")),
                                                                                 ("Interaction About", "Service / Care"), ("Actual Duration", "18m 42s")], k="130px", cls="lines") +
              '<div class="mt">%s</div>' % callout("", "Defaults are suggested based on client program, funding and interaction.") +
              '<div class="b ink mt" style="font-size:16px">Billable Details</div>' +
              stack(fld("Program", sel_("Support at Home (SAH)"), h=True, lw="120px"), fld("Funding Source", sel_("Care Management"), h=True, lw="120px"),
                    fld("Service Code", sel_("CM01 - Care Management (Individual)"), h=True, lw="120px"),
                    fld("Billable Duration", '<div><div class="seg" id="qi-duration">%s</div><div class="xs muted mt-s">Billed in 15-minute increments</div></div>' % durations, req=True),
                    fld("Rate (per hour)", inp("$156.00", ro=True), h=True, lw="120px"),
                    fld("Estimated Charge", '<div class="inp ro hl"><input id="qi-charge" value="$39.00" readonly></div>', h=True, lw="120px"),
                    fld("Remaining Budget", inp("$8,070.00", ro=True), h=True, lw="120px"),
                    fld("Reason / Adjustment Note", ta("Client requested additional information about upcoming service changes.", count="63/1000", h="70px"))) +
              '<div class="g" style="--cols:1fr 1.3fr;margin-top:auto;padding-top:16px">%s%s</div>' % (
                  '<div class="gc">%s</div>' % btn("Back", QI1, size="lg", kind="block"), '<div class="gc">%s</div>' % btn("Save Billable Service", P["1"], kind="primary lg block")))
    js = ('<script>(function () { var out = document.getElementById("qi-charge");'
          ' document.querySelectorAll("#qi-duration [data-min]").forEach(function (s) { s.addEventListener("click", function () {'
          ' out.value = "$" + (156 * parseInt(s.getAttribute("data-min"), 10) / 60).toFixed(2); }); }); })();</script>')
    return qi_shell("Mary Smith — Billable Service Details", drawer, False, js)
