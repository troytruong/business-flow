"""Enquiries — the four New Enquiry flows of the 2026-12 mockups.

Existing client (Jordan Lee, ENQ-000789), New client (Emily Wilson, ENQ-001246), New Supplier (Sunrise Community
Care, ENQ-001358) and Existing Supplier (ABC Care Services, ENQ-000478). They share the New Enquiry wizard
(Search → Verify Contact / Authority → Enquiry Reason → Enquiry Details → Review & Create) and an Enquiry Record
with tabs. The mockups call the reasons "Enquiry Type"; the prototype says "Enquiry Reason" (design decision D11).
"""
from lib import *
import pages_client as CL

# ---------------------------------------------------------------------------
# Chrome: the 2026-12 sidebar (PLANNING section, Providers & Suppliers, Brokers & Intermediaries)
# ---------------------------------------------------------------------------
_PEOPLE = [("PEOPLE", True), ("Clients", "users", CB_HOME), ("Enquiries", "user", HOME), ("Care Partners", "handshake", None),
           ("Workers", "user", None), ("Providers & Suppliers", "user", None)]
_REST = [("SERVICES", True), ("Service Catalogue", "list", None), ("Allied Health", "heart-pulse", None),
         ("OPERATIONS", True), ("Tickets", "ticket", None), ("Roster & Workforce", "calendar", None),
         ("Invoices & Claims", "receipt", None), ("Client Contributions", "coins", None),
         ("REPORTS", True), ("Reports & Insights", "report", None), ("ADMIN", False), ("Settings", "settings", None)]
_PLANNING = [("PLANNING", True), ("Calculator", "calc", CALC), ("Estimates", "chart-box", EST_DASH), ("Funding Plans", "file-dollar", None),
             ("Service Agreements", "clipboard", M2_DASH)]
CL.SIDEBARS.update({
    "v2": [("Dashboard", "home", INDEX)] + _PEOPLE + [("Brokers & Intermediaries", "user", None)] + _PLANNING + _REST,
    "v2home": [("Dashboard", "home", INDEX)] + _PEOPLE + _PLANNING + _REST,
})
for _v in ("v2", "v2home"):
    CL.BRANDS[_v] = ("ATS Pro Care", "ATS Tech Zone")
    CL.HELP[_v] = ("View user guide or contact support.", True)

SRC2 = "Search clients, organisations, brokers, enquiries, services, documents..."
PEOPLE = {"SC": ("Sarah Chen", "Care Manager", "blue")}


def topbar2(user="SC", search=SRC2):
    name, role, color = PEOPLE[user]
    return ('<header class="topbar"><label class="search" style="width:560px">%s<input type="search" placeholder="%s"></label>'
            '<span class="sp"></span>%s<a class="bell" href="#">%s<span>3</span></a>'
            '<div class="user">%s<div><b>%s</b><small>%s</small></div>%s</div></header>') % (
        ic("search"), esc(search), sel_("All Programs", w="190px"), ic("bell"), av(user, color), name, role, ic("chev-d"))


def app2(title, content, variant="v2", active="Enquiries", user="SC", search=SRC2):
    body = CL.sidebar_v(variant, active) + '<main class="main">' + topbar2(user, search) + \
        '<div class="content dense v2">' + content + "</div></main>"
    return document(title, body, "", "shell")


# ---------------------------------------------------------------------------
# Wizard components
# ---------------------------------------------------------------------------
REASON = "Enquiry Reason"
WIZ = ["Search", "Verify Contact / Authority", REASON, "Enquiry Details", "Review & Create"]


def hsteps(labels, cur, targets=None):
    """Inline stepper: steps before `cur` (1-based) are done."""
    out = []
    for i, lab in enumerate(labels, 1):
        state = "done" if i < cur else ("cur" if i == cur else "")
        mark = ic("check") if i < cur else str(i)
        t = targets[i - 1] if targets else None
        inner = '<i>%s</i><b>%s</b>' % (mark, lab)
        out.append(('<a class="hs-s %s" href="%s">%s</a>' % (state, L(t), inner)) if t else '<span class="hs-s %s">%s</span>' % (state, inner))
        if i < len(labels):
            out.append('<span class="hs-l"></span>')
    return '<div class="hs">%s</div>' % "".join(out)


def vprogress(title, labels, cur, targets=None, icon="calendar", final=False):
    """Right-hand progress list. `final` marks the last step complete and highlighted green."""
    rows = []
    for i, lab in enumerate(labels, 1):
        if final:
            state, mark = ("fin" if i == len(labels) else "done"), ic("check")
        else:
            state = "done" if i < cur else ("cur" if i == cur else "")
            mark = ic("check") if i < cur else str(i)
        t = targets[i - 1] if targets else None
        inner = '<i>%s</i>%s' % (mark, lab)
        rows.append(('<li class="%s"><a href="%s">%s</a></li>' % (state, L(t), inner)) if t else '<li class="%s"><span>%s</span></li>' % (state, inner))
    return card(title, '<ol class="vp">%s</ol>' % "".join(rows), icon=icon, color="soft", hcls="plain", cls="side")


def key_info(rows, title="Key Information", icon="info"):
    """rows: (label, icon, value)"""
    body = "".join('<dt>%s</dt><dd>%s%s</dd>' % (k, ic(i) if i else "", v) for k, i, v in rows)
    return card(title, '<dl class="ki">%s</dl>' % body, icon=icon, hcls="plain", cls="side")


def guidance(title, items, icon="info"):
    return card(title, '<ul class="gl">%s</ul>' % "".join("<li>%s<span>%s</span></li>" % (ic("check"), t) for t in items),
                icon=icon, hcls="plain", cls="side")


_FORK = ('<svg class="wf-fork" viewBox="0 0 200 22" preserveAspectRatio="none"><path d="M100 0V8M38 8H162M38 8V20M162 8V20"/>'
         '<path class="ah" d="M34 16l4 5 4-5M158 16l4 5 4-5"/></svg>')
_JOIN = ('<svg class="wf-fork" viewBox="0 0 200 22" preserveAspectRatio="none"><path d="M38 0V20M162 0V20"/>'
         '<path class="ah" d="M34 16l4 5 4-5M158 16l4 5 4-5"/></svg>')
_DOWN = '<span class="wf-down"></span>'


def workflow(long=False, broker=True):
    new = "New Record<br>(Client / Broker /<br>Supplier)" if broker else "New Record<br>(Client / Supplier)"
    out = ['<div class="wf"><div class="wf-b">New Enquiry</div>', _FORK,
           '<div class="wf-two"><div class="wf-b green">Existing Record<br>(Client / Supplier)</div><div class="wf-b purple">%s</div></div>' % new,
           _JOIN, '<div class="wf-b">Verify Contact / Authority</div>']
    if long:
        out += [_DOWN, '<div class="wf-b">Dynamic %s</div>' % REASON, _DOWN, '<div class="wf-b on">Capture Enquiry</div>', _DOWN,
                '<div class="wf-chain"><span>New</span>→<span>Assigned</span>→<span>In Progress</span>→<span>Waiting</span></div>']
    out.append("</div>")
    return card("Enquiry Workflow", "".join(out), icon="sitemap", hcls="plain", cls="side")


def rec_strip(r):
    """r: dict(initials, name, badge, badge_color, meta=[(icon, text)], right=html)"""
    meta = "".join('<span>%s%s</span>' % (ic(i) if i else "", t) for i, t in r["meta"])
    return ('<div class="card rstrip">%s<div class="rs-main"><div class="row"><b class="rs-name">%s</b>%s</div>'
            '<div class="rs-meta">%s</div></div><div class="rs-right">%s</div></div>') % (
        ('<span class="av lg slate sq">%s</span>' % ic(r["icon"])) if r.get("icon") else av(r["initials"], r.get("av", "lg slate")),
        r["name"], pill(r["badge"], r.get("badge_color", "green"), cls="lg"), meta, r.get("right", ""))


def status_dot(text, color="green"):
    return '<span class="sdot %s"></span>%s' % (color, text)


def foot(left, right):
    return '<div class="row between mt">%s%s</div>' % (left, right)


def wizard_page(title, crumbs_items, head_sub, step, main, side, targets, head_icon="enquiry", head_title="New Enquiry", labels=None):
    left = (crumbs(crumbs_items) + page_head(head_title, head_sub, head_icon) + hsteps(labels or WIZ, step, targets) + '<div class="v2s">%s</div>' % main)
    return app2(title, '<div class="g v2grid" style="--cols:minmax(0,1fr) 300px"><div class="gc">%s</div><div class="gc stack">%s</div></div>' % (
        left, "".join(side)))


def tick(text, on=True):
    return '<span class="tk %s">%s%s</span>' % ("on" if on else "", ic("check") if on else "", text)


def section_head(icon, title, sub="", color=""):
    return '<div class="sh2">%s<div><h2>%s</h2>%s</div></div>' % (
        '<span class="ib sq lg %s">%s</span>' % (color, ic(icon)), title, "<p>%s</p>" % sub if sub else "")


def opt_card(title, sub, icon, on=False, color="", target=None):
    inner = '<span class="oc-rd">%s</span><span class="ib soft lg %s">%s</span><div><b>%s</b><small>%s</small></div>' % (
        ic("check") if on else "", color, ic(icon), title, sub)
    if target:
        return '<a class="oc %s" href="%s">%s</a>' % ("on" if on else "", L(target), inner)
    return '<div class="oc %s">%s</div>' % ("on" if on else "", inner)


# ---------------------------------------------------------------------------
# New Enquiry entry (step 1 of every flow): choose Client or Supplier enquiry, search, then either link the
# enquiry to the selected existing record (Existing client / Existing Supplier flow) or create a new record
# (New client / New Supplier flow, which ends by converting the enquiry). The four "1.png" mockups are this
# one screen: Existing client/1 = client + match, New client/1 = client + no match, and the same for suppliers.
# ---------------------------------------------------------------------------
def pick_card(title, sub, icon, on=False, color="", nxt=None, off_msg=None):
    """Selectable option card; picking it points every [data-next-btn] at `nxt` (proto.js)."""
    inner = '<span class="oc-rd">%s</span><span class="ib soft lg %s">%s</span><div><b>%s</b><small>%s</small></div>' % (
        ic("check"), color, ic(icon), title, sub)
    attrs = (' data-next="%s"' % L(nxt)) if nxt else ' data-next="" data-msg="%s"' % esc(off_msg or "")
    return '<a class="oc%s%s" href="#"%s>%s</a>' % (" on" if on else "", "" if nxt else " off", attrs, inner)


def enquiry_search(kind, found):
    client = kind == "client"
    noun = "client" if client else "supplier"
    term = ("Jordan Lee" if found else "Emily Wilson") if client else ("ABC Care Services" if found else "Sunrise Community Care")
    steps = (EC_STEPS if found else NCL_STEPS) if client else (ES_STEPS if found else NS_STEPS)
    link_next, new_next = (EC["2"], NCL["2"]) if client else (ES["2"], NS["2"])
    etype = card(None, section_head("enquiry", "Enquiry Type", "Choose who this enquiry is for. The search and the rest of the workflow follow your choice.") +
                 '<div class="g mt" style="--cols:1fr 1fr">%s%s</div>' % (
                     opt_card("Client Enquiry", "For a client, a prospective client or their representative.", "users", client, "", None if client else EC["1"]),
                     opt_card("Supplier Enquiry", "For a supplier, provider or organisation.", "building", not client, "purple", ES["1"] if client else None)))
    search = card(None, section_head("search", "Step 1: %s Search" % noun.capitalize(), "Search to check if the %s already exists in the system." % noun) +
                  '<div class="row mt"><div style="flex:1">%s</div>%s</div>' % (inp(term, icon="search", icon_r="x"), btn("Search", None, "primary", size="lg")) +
                  '<p class="hint">%s %s</p>' % (ic("info"), "Search by name, date of birth, phone, email, client ID or NDIS/participant number." if client
                                                  else "Search by organisation name, ABN/ACN, trading name, contact name, phone or email."))
    if found and client:
        row = ('<div class="sres on"><input type="checkbox" checked>%s<div><b>Jordan Lee</b><small>Client &nbsp;|&nbsp; CL-000458</small></div>'
               '<div class="sres-prog">%s<div><small>Program</small>Support at Home (SAH)</div></div>'
               '<span class="row">%s0412 345 678</span><span class="row">%sjordan.lee@email.com</span>%s</div>') % (
            av("JL", "slate"), ic("home"), ic("phone"), ic("mail"), pill("Active", "green", cls="round"))
    elif found:
        row = ('<div class="sres on"><input type="checkbox" checked><span class="av slate sq">%s</span><div><b>ABC Care Services</b><small>Supplier &nbsp;|&nbsp; SUP-000128</small></div>'
               '<div><small>ABN</small><br>12 345 678 901</div><div><small>Primary Contact</small><br>James Carter</div>'
               '<span class="row">%s0412 222 333</span>%s</div>') % (ic("building"), ic("phone"), pill("Active", "green", cls="round"))
    if found:
        results = card("Search Results <small>(1 match found)</small>", row, acts=a("Show all results (1)", None, "lnk b"), hcls="plain")
    else:
        results = card("Search Results <small>(0 matches found)</small>", callout(
            "No matching %s found" % noun, "We couldn't find an existing %s for “%s”." % (noun, term), "", "info"), hcls="plain")
    who = "Jordan Lee" if client else "ABC Care Services"
    todo = card("What would you like to do?", '<div class="g" data-pick style="--cols:1fr 1fr">%s%s</div>' % (
        pick_card("Continue with Existing Record", ("Link this enquiry to the selected %s (%s)." % (noun, who)) if found
                  else "Select an existing %s from the search results to link this enquiry." % noun, "link", found, nxt=link_next if found else None,
                  off_msg="No existing %s is selected. Search again, or create a new record." % noun),
        pick_card("Create a New Record", "Create a new %s enquiry that is not linked to an existing %s. Convert it to a %s once qualified." % (noun, noun, noun),
                  "file", not found, "orange", new_next)), hcls="plain")
    nxt = btn("Next: Verify Contact / Authority", link_next if found else new_next, "primary", size="lg", icon_r="arrow-r").replace("<a ", "<a data-next-btn ", 1)
    main = etype + search + results + todo + foot(btn("Cancel", HOME, size="lg"), nxt)
    side = [vprogress("Enquiry Progress", WIZ, 1, steps),
            guidance("Search Guidance", ["Choose a client or supplier enquiry.", "Search before creating a new record.",
                                         "If a match is found, select it and continue with the existing record.",
                                         "If no match is found, create a new %s enquiry." % noun]),
            workflow(broker=False)]
    title = "New Enquiry — %s Enquiry (%s)" % (noun.capitalize(), ("existing %s found" % noun) if found else "no match, new %s" % noun)
    return wizard_page(title, [("Enquiries", HOME), ("New Enquiry", None)],
                       "Choose a client or supplier enquiry, then search for an existing record or create a new one.", 1, main, side, steps)


# ---------------------------------------------------------------------------
# Existing client — Jordan Lee (CL-000458), ENQ-000789
# ---------------------------------------------------------------------------
EC = {k: EEC + "%s.html" % k for k in ["1", "2", "3", "4", "5", "6", "7", "8", "8.1", "9", "10", "11", "12", "13", "14"]}
EC_STEPS = [EC["1"], EC["2"], EC["3"], EC["4"], EC["5"]]
JL_KEY = [("Client", "user", "Jordan Lee"), ("Client ID", "id", "CL-000458"), ("Program", "home", "Support at Home (SAH)"),
          ("Status", None, status_dot("<b>Active</b>"))]
JL_STRIP = dict(initials="JL", name="Jordan Lee", badge="Existing Client",
                meta=[("user", "Client ID: CL-000458"), ("calendar", "DOB: 14 Mar 1948 (78 yrs)"), ("phone", "0412 345 678"),
                      ("mail", "jordan.lee@email.com"), (None, status_dot("Status: <b>Active</b>"))],
                right=pill("Program: Support at Home (SAH)", "purple", "home") + ' <a class="blue" href="#">%s</a>' % ic("ext"))
EC_CRUMBS = [("Enquiries", HOME), ("New Enquiry", None)]
EC_SUB = "Create a new enquiry or link to an existing client, supplier or broker."
REASONS_SELECTED = card("Selected %ss" % REASON, '<div class="selt">%s</div>' % "".join(
    '<div class="selt-r %s">%s<b>%s</b>%s</div>' % (c, ic(i), t, ic("x")) for i, t, c in [
        ("calendar", "Booking / Appointment", "blue"), ("coins", "Funding / Budget", "purple")]), icon="calendar", hcls="plain", cls="side")


def ec_search():
    return enquiry_search("client", True)


def verify_summary(items):
    """items: (icon, title, value_html, color)"""
    return '<div class="vsum">%s</div>' % "".join(
        '<div class="vs %s">%s<div><b>%s</b><span>%s</span></div></div>' % (c, ic(i), t, v) for i, t, v, c in items)


def ec_verify():
    a_ = card("A. Contact Details (Enquirer)", stack(
        fld("Contact Name", inp("Jordan Lee"), req=True),
        fld("Phone", '<div class="row">%s<a class="ibtn" href="#">%s</a></div>' % (inp("0412 345 678", icon="phone"), ic("chat")), req=True),
        fld("Email", inp("jordan.lee@email.com", icon="mail")),
        fld("Preferred Contact Method", sel_("Phone", icon="phone")),
        fld("Best Contact Time", sel_("Anytime", icon="clock"))), icon="user", hcls="plain", cls="sub")
    b_ = card("B. Identity Verification", stack(
        fld("Verification Method", sel_("PIN (Phone Verification)", icon="phone"), req=True),
        fld("Enter PIN Provided by Caller", '<div class="row">%s%s</div>' % (inp("•••••", icon_r="eye"), btn("Verify", None, "primary", icon="check")), req=True),
        callout("PIN verified", "Caller's identity has been verified<br>(Verified at 24 Sep 2026, 2:18pm).", "ok", "check-circle")),
        icon="id", hcls="plain", cls="sub")
    c_ = card("C. Authority to Enquire", stack(
        fld("Authority Type", sel_("Participant / Self", icon="user"), req=True),
        fld("Authority Evidence", inp("No file selected", icon="clip", icon_r="upload")),
        callout("Authority confirmed", "Participant is authorised to enquire on their own behalf.", "ok", "check-circle")),
        icon="shield", hcls="plain", cls="sub")
    d_ = card("D. Verification Summary", verify_summary([
        ("id", "Identity", tick("Verified") + "<br>(PIN)", "green"), ("phone", "Contact Details", tick("Confirmed"), "green"),
        ("users", "Relationship", "Self<br>(Participant)", "purple"), ("shield", "Authority", tick("Confirmed"), "green"),
        ("file", "Evidence", tick("Not required", False), "")]), icon="clipboard", hcls="plain", cls="sub")
    main = rec_strip(JL_STRIP) + card(None, section_head("shield", "Verify Contact / Authority",
                                                          "Confirm the enquirer's identity, relationship to the client and their authority to make this enquiry.") +
                                       g("1fr 1fr 1fr", a_, b_, c_) + '<div class="mt"></div>' + d_) + \
        foot(btn("Back to Search", EC["1"], size="lg", icon="arrow-l"), btn("Next: %s" % REASON, EC["3"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 2, EC_STEPS), key_info(JL_KEY),
            guidance("Verification Guidance", ["Confirm the enquirer's contact details.", "Verify the enquirer's identity (e.g. PIN, ID).",
                                               "Confirm their relationship to the client.",
                                               "Confirm they have authority to make this enquiry on behalf of the client."], "pin"),
            workflow()]
    return wizard_page("New Enquiry — Verify Contact / Authority", EC_CRUMBS, EC_SUB, 2, main, side, EC_STEPS)


REASON_TILES = [("calendar", "blue", "Booking /<br>Appointment", "Schedule, reschedule or cancel a service, assessment or meeting."),
                ("coins", "orange", "Funding /<br>Budget", "Enquiry about funding, budget, eligibility or contribution."),
                ("file-dollar", "red", "Statement /<br>Account", "Request for statement, account balance or billing enquiry."),
                ("receipt", "blue", "Invoice /<br>Billing", "Enquiry about an invoice, charge, payment or adjustment."),
                ("users", "orange", "Client Contribution /<br>Payment", "Questions about client contribution, fees or payment options."),
                ("refresh", "green", "Service Change", "Change, add or cancel existing services (e.g. frequency, hours)."),
                ("folder", "purple", "Documents /<br>Information", "Request for documents, reports or general information."),
                ("chat", "red", "Complaint /<br>Feedback", "Raise a complaint, concern or provide feedback."),
                ("clipboard", "blue", "Plan Review /<br>Update", "Enquiry about care plan, review, reassessment or update."),
                ("megaphone", "orange", "General Enquiry", "Other enquiry not listed above (e.g. advice, referral, support).")]


def reason_tiles(selected, tiles=None):
    tiles = tiles or REASON_TILES
    return '<div class="rtiles">%s</div>' % "".join(
        '<div class="rtile %s"><input type="checkbox"%s><span class="rt-ic %s">%s</span><b>%s</b><small>%s</small></div>' % (
            "on" if i in selected else "", " checked" if i in selected else "", c, ic(icn), t, s)
        for i, (icn, c, t, s) in enumerate(tiles))


def ec_reason():
    rows = [("calendar", "blue", "Booking /<br>Appointment", fld("Enquiry Sub-Type", sel_("Book New Appointment"), req=True),
             fld("Preferred Date / Range", '<div class="inp">%s<span class="blue">Fro</span> 02 Oct 2026 &nbsp;–&nbsp; <span class="blue">To</span> 09 Oct 2026</div>' % ic("calendar")),
             fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True)),
            ("coins", "purple", "Funding /<br>Budget", fld("Enquiry Sub-Type", sel_("Funding &amp; Budget Enquiry"), req=True),
             fld("Topic", sel_("Eligibility / Budget Review")), fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True))]
    sel_rows = "".join('<div class="selrow"><div class="sr-name %s">%s<b>%s</b></div>%s%s%s<a class="sr-del" href="#">%s</a></div>' % (
        c, ic(i), t, f1, f2, f3, ic("trash")) for i, c, t, f1, f2, f3 in rows)
    selected = card("Selected %ss <small>(2)</small>" % REASON, sel_rows +
                    '<div class="row top mt">%s<div style="flex:1"><b class="small ink">Enquiry Summary</b> <span class="muted small">(optional)</span>%s</div></div>' % (
                        ic("chat"), ta("Jordan would like to book a service appointment for next week and also seek advice on his current funding and budget for ongoing services.", count="115 / 1000")),
                    icon="list", sub="Provide key details for each selected enquiry reason.", acts=btn("Add Another %s" % REASON, None, icon="plus", size="sm"), hcls="plain", cls="sub")
    main = rec_strip(JL_STRIP) + card(None, section_head("layers", "Step 3: %s" % REASON,
                                                          "Select one or more main reasons for this enquiry. The enquiry can include multiple reasons (e.g. booking and funding).") +
                                       '<p class="small b ink" style="margin:6px 0">A. Select %s(s) (multiple selection)</p>' % REASON + reason_tiles({0, 1}) +
                                       '<div class="mt"></div>' + selected) + \
        foot(btn("Back: Verify Contact / Authority", EC["2"], size="lg", icon="arrow-l"), btn("Next: Enquiry Details", EC["4"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 3, EC_STEPS), key_info(JL_KEY), REASONS_SELECTED, workflow(long=True)]
    return wizard_page("New Enquiry — %s" % REASON, EC_CRUMBS, EC_SUB, 3, main, side, EC_STEPS)


def ec_details():
    over = card("A. Enquiry Overview", form([
        fld("Enquiry Title", inp("Book service appointment & funding / budget advice"), req=True),
        fld("Enquiry Date", inp("25 Nov 2026", icon="calendar"), req=True),
        fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True),
        fld("Preferred Response By", inp("02 Dec 2026", icon="calendar"))], "2fr 1fr 1fr 1fr"), icon="users", hcls="plain", cls="sub")
    booking = card("Booking / Appointment Details", form([
        fld("Request Type", sel_("Book New Appointment"), req=True), fld("Service / Support", sel_("Occupational Therapy"), req=True),
        fld("Preferred Date / Time", '<div class="row">%s%s</div>' % (inp("02 Dec 2026", icon="calendar"), inp("10:00 AM", icon="clock", icon_r="chev-d"))),
        fld("Location / Delivery", sel_("Client's Home"), req=True)], "1fr 1fr"), icon="calendar", hcls="plain", cls="sub")
    funding = card("Funding / Budget Enquiry Details", stack(
        fld("Enquiry Topic", sel_("Eligibility / Budget Review"), req=True),
        '<div><b class="small">Specific Questions / Areas</b><div class="stack" style="--gap:2px">%s</div></div>' % "".join(
            "<div>%s</div>" % cbx(t, c) for t, c in [("Check current funding balance", True), ("Confirm service eligibility", True),
                                                      ("Discuss budget options / allocation", False), ("Other (please specify)", False)])),
        icon="coins", hcls="plain", cls="sub")
    by_reason = card("B. Enquiry Details by Type", '<div class="rtabs"><span class="on">%sBooking / Appointment%s</span><span>%sFunding / Budget%s</span></div>' % (
        ic("calendar"), ic("check-circle"), ic("coins"), ic("check-circle")) + g("1fr 1fr", booking, funding), icon="layers", hcls="plain", cls="sub")
    extra = g("1fr 1fr",
              card("C. Additional Information <small>(Optional)</small>", fld("Notes / Request Details", ta(
                  "Jordan would like to book an Occupational Therapy appointment at home next week.\nHe would also like advice on his current funding balance and options for ongoing services.",
                  count="146 / 1000")), icon="chat", hcls="plain", cls="sub"),
              card("D. Attachments <small>(Optional)</small>", '<div class="upload col">%s<div>Drag and drop files here, or <a class="lnk" href="#">click to browse</a>'
                   '<small>Supports: PDF, DOCX, XLSX, JPG, PNG (Max 10 MB per file)</small></div></div>' % ic("upload"), icon="clip", hcls="plain", cls="sub"))
    main = rec_strip(JL_STRIP) + card(None, section_head("edit", "Step 4: Enquiry Details",
                                                          "Capture the details for the selected enquiry reason(s). Provide as much information as possible to help with assessment and action.") +
                                       over + '<div class="mt"></div>' + by_reason + '<div class="mt"></div>' + extra) + \
        foot(btn("Back: %s" % REASON, EC["3"], size="lg", icon="arrow-l"), btn("Next: Review &amp; Create", EC["5"], "primary", size="lg", icon_r="arrow-r"))
    nxt = card("Next Step", '<p class="small" style="margin:0 0 8px">Review all enquiry information and create the enquiry.</p><ul class="gl big">%s</ul>' % "".join(
        "<li>%s<span>%s</span></li>" % (ic("check") if d else ic("circle"), t) for t, d in [
            ("Existing client selected", True), ("Contact / authority verified", True), ("Enquiry reason(s) selected", True), ("Review and create enquiry", False)]),
        icon="flag", hcls="plain", cls="side")
    side = [vprogress("Enquiry Progress", WIZ, 4, EC_STEPS), key_info(JL_KEY), REASONS_SELECTED, nxt]
    return wizard_page("New Enquiry — Enquiry Details", EC_CRUMBS, EC_SUB, 4, main, side, EC_STEPS)


def ec_review():
    banner = ('<div class="okbanner">%s<div><h2>Enquiry Created Successfully</h2><p>The enquiry has been created and is now in <b>Assigned</b> status.</p></div>'
              '<div class="okb-box">%s<div><small>Enquiry No.</small><b>ENQ-000789</b></div></div>'
              '<div class="okb-box">%s<div><small>Status</small>%s</div></div></div>') % (
        '<span class="ib green lg">%s</span>' % ic("check"), ic("clipboard"), ic("layers"), pill("Assigned", "purple", cls="lg"))
    summ = ('<div class="esum"><div><small>Enquiry Title</small><b>Book service appointment &amp; funding / budget advice</b></div>'
            '<div>%s<span><small>Created On</small>25 Nov 2026, 3:25pm</span></div><div>%s<span><small>Created By</small>Sarah Chen</span></div>'
            '<div><span class="sdot orange"></span><span><small>Priority</small><b>Medium</b></span></div></div>') % (ic("calendar"), ic("user"))
    contact = card("Contact &amp; Authority", kv([("Contact Name", "Jordan Lee"), ("Phone", ic("phone") + " 0412 345 678"),
                                                 ("Email", ic("mail") + " jordan.lee@email.com"), ("Authority", ic("users") + " Participant / Self"),
                                                 ("Verification", ic("check-circle", "green") + " PIN verified (Phone)"), ("Relationship", "Self (Participant)")],
                                                k="100px", cls="lines icons"), icon="user", hcls="plain", cls="sub")
    reasons = card("%s(s)" % REASON, '<div class="row wrap">%s%s</div>' % (
        pill(ic("calendar") + " Booking / Appointment " + ic("check-circle"), "green", cls="lg"),
        pill(ic("coins") + " Funding / Budget " + ic("check-circle"), "purple", cls="lg")), icon="layers", hcls="plain", cls="sub")
    req = card("Request Details", '<div class="rq">%s<div><b>Booking / Appointment</b><small>Book New Appointment - Occupational Therapy</small>'
               '<div class="row small">%s 02 Dec 2026 &nbsp; %s 10:00 AM &nbsp; %s Client\'s Home</div></div></div>'
               '<div class="rq">%s<div><b>Funding / Budget</b><small>Eligibility / Budget Review</small>%s%s</div></div>' % (
                   ic("calendar"), ic("calendar"), ic("clock"), ic("pin"), ic("coins"),
                   '<div class="tk on">%sCheck current funding balance</div>' % ic("check"), '<div class="tk on">%sConfirm service eligibility</div>' % ic("check")),
               icon="calendar", hcls="plain", cls="sub")
    notes = card(None, '<div class="row top">%s<div><b class="ink">Notes / Request Details</b><p class="small" style="margin:4px 0 0">Jordan would like to book an Occupational Therapy appointment at home next week. He would also like advice on his current funding balance and options for ongoing services.</p></div></div>' % ic("file"))
    main = rec_strip(JL_STRIP) + banner + card("Enquiry Summary", summ + g("1fr 1fr", contact, stack(reasons, req)), icon="clipboard",
                                               acts=btn("View Enquiry", EC["6"], icon_r="ext", size="sm"), hcls="plain") + '<div class="mt"></div>' + notes + \
        foot(btn("Create Another Enquiry", NEWENQ, size="lg", icon="arrow-l"), btn("Go to Enquiry Record", EC["6"], "primary", size="lg", icon_r="arrow-r"))
    created = key_info([("Enquiry No.", None, "ENQ-000789"), ("Client", "user", "Jordan Lee"), ("Client ID", "id", "CL-000458"),
                        ("Program", "home", "Support at Home (SAH)"), ("%ss" % REASON, "layers", "Booking, Funding"),
                        ("Status", "layers", pill("Assigned", "purple")), ("Priority", None, '<span class="sdot orange"></span><b>Medium</b>'),
                        ("Created By", "user", "Sarah Chen"), ("Created On", "calendar", "25 Nov 2026, 3:25pm")], "Enquiry Details (Created)")
    acts = card("Next Actions", stack(btn("View Enquiry", EC["6"], "primary", icon_r="ext", size="lg").replace('class="btn', 'class="btn block'),
                                      *[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
                                          ("users", "Assign to Team / Care Manager", EC["6"]), ("chat", "Add Interaction / Note", EC["8.1"]),
                                          ("calendar", "Schedule Appointment", EC["9"]), ("calc", "Start Estimate (if required)", ENE + "1.html")]]),
                icon="bolt", color="yellow", hcls="plain", cls="side")
    side = [vprogress("Enquiry Progress", WIZ, 5, EC_STEPS, final=True), created, acts]
    return wizard_page("New Enquiry — Review &amp; Create", EC_CRUMBS, EC_SUB, 5, main, side, EC_STEPS)


# ---------------------------------------------------------------------------
# Enquiry record — shared shell (header, record strip, enquiry bar, boxed tabs)
# ---------------------------------------------------------------------------
TAB_ICONS = {"Overview": "home", "Linked Clients": "users", "Interactions": "chat", "Linked Enquiries": "link", "Appointments": "calendar",
             "Estimates": "calc", "Fees & Invoices": "dollar", "Documents": "folder", "Internal Notes": "file", "History": "history",
             "Commercial Agreement": "handshake", "Workers": "users", "Linked Records": "link", "Contacts": "user"}


def btabs(tabs, active, targets):
    """tabs: labels with their drawn counts, e.g. 'Interactions (1)'. The label before ' (' picks the icon and target."""
    out = []
    for t in tabs:
        key = t.split(" (")[0]
        cls = "on" if key == active else ""
        out.append('<a class="%s" href="%s">%s%s</a>' % (cls, L(targets.get(key)), ic(TAB_ICONS.get(key, "file")), esc(t)))
    return '<nav class="btabs">%s</nav>' % "".join(out)


def enq_bar(items):
    """items: (icon, label, value_html)"""
    return '<div class="card ebar">%s</div>' % "".join(
        '<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i) if i else "", k, v) for i, k, v in items)


def tab_head(icon, title, sub, acts=""):
    return '<div class="th2">%s<div><h2>%s</h2><p>%s</p></div><div class="acts">%s</div></div>' % (
        '<span class="th2-ic">%s</span>' % ic(icon), title, sub, acts)


def mini_stats(items):
    """items: (icon, color, value, label)"""
    return '<div class="mstats">%s</div>' % "".join(
        '<div class="ms %s"><span class="ib soft %s">%s</span><div><b>%s</b><small>%s</small></div></div>' % (c, c, ic(i), v, l) for i, c, v, l in items)


def wf_steps(states):
    """states: (label, state) — state: done | cur | todo"""
    out = []
    for i, (lab, st) in enumerate(states):
        mark = ic("check") if st == "done" else ""
        out.append('<div class="ws %s"><i>%s</i><span>%s</span></div>' % (st, mark, lab))
    return '<div class="wsteps">%s</div>' % "".join(out)


EC_TARGETS = {"Overview": EC["6"], "Linked Clients": EC["7"], "Interactions": EC["8"], "Linked Enquiries": EC["9"], "Appointments": EC["10"],
              "Estimates": EC["11"], "Fees & Invoices": None, "Documents": EC["12"], "Internal Notes": EC["13"], "History": EC["14"]}
EC_TABS_FULL = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (3)", "Appointments (1)", "Estimates (1)",
                "Fees & Invoices (0)", "Documents (4)", "Internal Notes (3)", "History"]
EC_BAR = enq_bar([("clipboard", "Enquiry No.", "ENQ-000789"), (None, "Enquiry Title", "Book service appointment &amp; funding / budget advice"),
                  ("calendar", "Created On", "25 Nov 2026, 3:25pm"), ("user", "Created By", "Sarah Chen"),
                  (None, "Priority", '<span class="sdot orange"></span>Medium')])
JL_STRIP_REC = dict(JL_STRIP, meta=JL_STRIP["meta"][:4],
                    right='<div class="rs-rcol"><div class="row">%s <a class="blue" href="#">%s</a></div><div>%s</div></div>' % (
                        pill("Program: Support at Home (SAH)", "purple", "home"), ic("ext"), status_dot("Status: <b>Active</b>")))


def ec_record(title, active, tabs, content, desc="View and manage enquiry details, interactions, appointments, documents and history.",
              overlay=""):
    acts = btn("Edit", None, icon="pencil") + btn("Add Interaction", EC["8.1"], icon="chat") + btn("Schedule Appointment", EC["10"], icon="calendar") + \
        menu_btn("More", [("calc", "Create Estimate", ENE + "1.html"), ("upload", "Upload Document", EC["12"]),
                          ("history", "View History", EC["14"])])
    body = crumbs([("Enquiries", HOME), ("Enquiry Record: ENQ-000789", None)]) + page_head("Enquiry Record", desc, "clipboard", acts) + \
        rec_strip(JL_STRIP_REC).replace("card rstrip", "card rstrip white") + EC_BAR + btabs(tabs, active, EC_TARGETS) + \
        '<div class="card tabpane">%s</div>' % content + overlay
    return app2("Enquiry Record ENQ-000789 — " + title, body)


def ec_overview():
    details = card("Enquiry Details", kv([("Enquiry No.", "ENQ-000789"), ("Enquiry Title", "Book service appointment &amp; funding / budget advice"),
                                          ("Client", 'Jordan Lee (CL-000458) <a class="blue" href="%s">%s</a>' % (L(CB_OVERVIEW), ic("ext"))),
                                          ("Program", pill("Support at Home (SAH)", "purple", "home")),
                                          (REASON, pill("Service Booking &amp; Funding Advice", "blue")),
                                          ("Priority", '<span class="sdot orange"></span>Medium'), ("Status", pill(status_dot("In Progress"), "green")),
                                          ("Owner", ic("user") + " Sarah Chen (Care Manager)"), ("Created On", "25 Nov 2026, 3:25pm"),
                                          ("Last Updated", "27 Nov 2026, 4:20pm")], k="96px", cls="icons"), icon="clipboard", hcls="plain", cls="sub")
    workflow_ = card("Enquiry Workflow", wf_steps([("New", "done"), ("Assigned", "done"), ("In Progress", "cur"), ("Waiting", "todo"),
                                                    ("Resolved", "todo"), ("Closed", "todo")]), icon="link", hcls="plain", cls="sub")
    funding = card("Funding Snapshot (SAH)", '<div class="fsnap"><div class="blue">%s<span><small>Total Funding</small><b>$14,280.00</b></span></div>'
                   '<div class="orange">%s<span><small>Committed</small><b>$4,960.00</b></span></div>'
                   '<div class="green">%s<span><small>Available</small><b>$9,320.00</b></span></div></div>'
                   '<div class="fsnap-note">%s Based on current SAH funding. View full details in Estimates. <a class="lnk" href="%s">View Funding Details %s</a></div>' % (
                       ic("card"), ic("calendar"), ic("coins"), ic("info"), L(CBC + "Client 6.1.html"), ic("ext")),
                   icon="layers", hcls="plain", cls="sub")
    quick = card("Quick Actions", stack(*[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
        ("calendar", "Schedule Appointment", EC["10"]), ("calc", "Create Estimate", ENE + "1.html"),
        ("chat", "Add Interaction", EC["8.1"]), ("file", "Upload Document", EC["12"])]],
        menu_btn("More Actions", [("history", "View History", EC["14"]), ("file", "Internal Notes", EC["13"])]).replace("menu-wrap", "menu-wrap block")),
        icon="bolt", hcls="plain", cls="sub")
    purpose = card("Purpose / Request", '<ul class="dots"><li>Book an Occupational Therapy (OT) appointment at home.</li>'
                   '<li>Discuss current SAH funding balance and budget options for ongoing services.</li></ul>', icon="target", hcls="plain", cls="sub")
    recent = card("Recent Activity", "".join('<div class="ra">%s<div><b>%s</b> – %s</div><small>%s</small>%s</div>' % (
        '<span class="ib soft %s">%s</span>' % (c, ic(i)), t, d, w, av("SC", "sm slate")) for i, c, t, d, w in [
        ("chat", "purple", "Interaction", "Followed up with Jordan to confirm OT appointment and provided funding update.", "27 Nov 2026, 4:20pm"),
        ("calendar", "", "Appointment", "OT booked for 02 Dec 2026, 10:00 AM – 10:45 AM.", "25 Nov 2026, 3:55pm"),
        ("file", "", "Document", "Funding Balance – Client Enquiry.pdf (286 KB) added.", "25 Nov 2026, 3:50pm")]),
        icon="history", acts=a("View All", EC["14"], "lnk small b"), hcls="plain", cls="sub")
    nxt = card("Next Actions", "".join('<div class="na">%s<span>%s</span><small>%s Due: %s</small></div>' % (
        '<input type="checkbox">', t, ic("calendar"), d) for t, d in [
        ("Confirm appointment with Jordan (SMS / Email)", "28 Nov 2026"), ("Prepare OT referral and relevant documents", "01 Dec 2026"),
        ("Update funding and service booking after appointment", "03 Dec 2026")]), icon="list-check", hcls="plain", cls="sub")
    content = tab_head("home", "Overview", "Enquiry summary, progress, key details and next steps.") + \
        g("1fr 1.15fr 0.85fr", details, stack(workflow_, funding), quick) + '<div class="mt"></div>' + g("1fr 1.35fr 1.15fr", purpose, recent, nxt)
    return ec_record("Overview", "Overview", EC_TABS_FULL, content,
                     "View and manage enquiry details, interactions, appointments, estimates, documents and history.")


def ec_linked_clients():
    rows = [
        ['<div class="who">%s<div><b>Jordan Lee</b><small>CL-000458</small>%s</div></div>' % (av("JL", "lg slate"), pill(ic("star") + " Primary Client", "green")),
         '<div class="row">%s<span>Participant /<br>Service Recipient</span></div>' % ic("user"),
         '<div class="row">%s<span>Support at Home<br>(SAH)</span></div>' % ic("home"), pill(status_dot("Active"), "green", cls="round"),
         '<div class="kd">%s DOB: 14 Mar 1948 (78 yrs)<br>%s 0412 345 678<br>%s jordan.lee@email.com<br>%s Client\'s Home</div>' % (
             ic("calendar"), ic("phone"), ic("mail"), ic("pin")),
         '<div class="row">%s%s</div>' % (btn("View Client", CB_OVERVIEW, icon_r="ext", size="sm"), ic("more-v"))],
        ['<div class="who">%s<div><b>Melissa Lee</b><small>CL-000987</small>%s</div></div>' % (av("ML", "lg purple"), pill(ic("user") + " Linked Contact", "blue")),
         '<div class="row">%s<span>Family Member /<br>Named Contact<br><small class="muted">(Daughter)</small></span></div>' % ic("user"),
         '<div class="row">%s<span>Support at Home<br>(SAH)</span></div>' % ic("home"), pill(status_dot("Active"), "green", cls="round"),
         '<div class="kd">%s 0403 228 961<br>%s melissa.lee@email.com<br>%s Primary contact for appointments and service coordination.</div>' % (
             ic("phone"), ic("mail"), ic("file")),
         '<div class="row">%s%s</div>' % (btn("View Client", CB_OVERVIEW, icon_r="ext", size="sm"), ic("more-v"))]]
    content = tab_head("users", "Linked Clients (2)", "Clients related to this enquiry (e.g. primary client, participant, family member, person of interest).",
                       btn("Link Client", None, icon="plus") + menu_btn("Manage Links", [("link", "Link Client", None), ("x", "Remove Link", None)], icon="settings")) + \
        '<div class="row top" style="gap:10px">%s<div class="ctx">%s<div><b>Enquiry Context</b><small>Booking an OT appointment and funding / budget advice.</small></div></div></div>' % (
            mini_stats([("users", "blue", "2", "Total Linked Clients"), ("user", "green", "1", "Primary Client"),
                        ("users", "purple", "1", "Family / Representative"), ("home", "blue", "1", "Client in SAH")]), ic("file")) + \
        table(["Client", "Relationship / Role", "Program(s)", "Status", "Key Details", "Actions"], rows, "v2t") + \
        callout("Notes (Linked Clients)", '<ul><li>Jordan Lee is the primary client and participant for this enquiry.</li>'
                '<li>Melissa Lee (daughter) is a nominated contact for booking and communication.</li></ul>')
    tabs = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries", "Appointments (1)", "Fees & Invoices", "Documents (0)",
            "Internal Notes", "History"]
    return ec_record("Linked Clients", "Linked Clients", tabs, content)


def overlay(inner, kind="drawer", width=None):
    """A drawer (right) or centred modal over the dimmed page, as the mockups draw them."""
    st = (' style="width:%s"' % width) if width else ""
    return '<div class="ov2"><div class="ov2-%s"%s>%s</div></div>' % (kind, st, inner)


def ov_head(icon, title, sub, close):
    return '<div class="ovh">%s<div><h2>%s</h2><p>%s</p></div><a class="x" href="%s">%s</a></div>' % (
        '<span class="th2-ic">%s</span>' % ic(icon), title, sub, L(close), ic("x"))


def type_btns(items, on):
    """items: (icon, label)"""
    return '<div class="tbtns">%s</div>' % "".join('<span class="%s">%s%s</span>' % ("on" if l == on else "", ic(i), l) for i, l in items)


EC_TABS_8 = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries", "Appointments (1)", "Fees & Invoices", "Documents (0)",
             "Internal Notes", "History"]


def ec_interactions_content():
    row = ('<div class="irow"><div class="irow-top">%s</div><div class="irow-sum"><div class="row top">%s<div><b>Summary Notes</b>'
           '<p>Jordan asked to book an Occupational Therapy appointment at home and requested advice about his current funding balance and service eligibility.</p></div></div>'
           '<div class="row top">%s<div><b>Related %ss</b><div class="row wrap">%s%s</div></div></div></div></div>') % (
        '<span class="row">%s<b>Phone Call</b></span><span>Initial enquiry call</span><span class="row">%s25 Nov 2026,<br>3:25pm</span>'
        '%s<span class="row">%sSarah Chen</span>%s%s' % (ic("phone", "green"), ic("calendar"), pill(ic("arrow-d") + " Inbound", "purple"), ic("user"),
                                                        pill("Follow-up required", "orange", cls="lg"), ic("more-v")),
        ic("file"), ic("tag"), REASON, pill("Booking / Appointment", "blue"), pill("Funding / Budget", "blue"))
    table_ = '<div class="card ilist"><div class="ihead"><span>Type</span><span>Subject</span><span>Date/Time</span><span>Direction</span><span>Logged By</span><span>Outcome</span><span>Actions</span></div>%s</div>' % row
    empty = '<div class="empty2">%s<b>No further interactions yet</b><p>Add a call, email, note or other communication to build a complete record of this enquiry.</p>%s</div>' % (
        ic("chat"), btn("Add Interaction", EC["8.1"], icon="plus", size="sm"))
    summary = card("Interaction Summary", '<div class="isum">%s</div>' % "".join(
        '<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i), k, v) for i, k, v in [
            ("calendar", "Last Contact", "25 Nov 2026, 3:25pm"), ("phone", "Preferred Contact Method", "Phone (0412 345 678)"),
            ("calendar", "Next Follow-up Due", "30 Nov 2026")]) +
        '<div class="row mt-s"><b class="ink">%s Quick Actions</b></div>' % ic("bolt") +
        stack(*[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
            ("plus", "Add Interaction", EC["8.1"]), ("mail", "Send Email", None), ("phone", "Log Phone Call", EC["8.1"]), ("list-check", "Create Follow-up Task", None)]]),
        icon="bars", hcls="plain", cls="sub")
    left = mini_stats([("chat", "blue", "1", "Total Interactions"), ("phone", "green", "1", "Calls"), ("mail", "purple", "0", "Emails"),
                       ("file", "purple", "0", "Notes"), ("calendar", "blue", "25 Nov 2026, 3:25pm", "Last Contact")]).replace(
        '<b>25 Nov 2026, 3:25pm</b><small>Last Contact</small>', '<small>Last Contact</small><b class="sm">25 Nov 2026, 3:25pm</b>') + \
        '<div class="mt"></div>' + table_ + '<div class="mt"></div>' + empty
    return tab_head("chat", "Interactions (1)", "Track calls, emails, notes and follow-up communication for this enquiry.",
                    btn("Add Interaction", EC["8.1"], icon="plus", size="sm") + btn("Send Email", None, icon="mail", size="sm") +
                    btn("Log Phone Call", EC["8.1"], icon="phone", size="sm") + btn("Create Follow-up Task", None, icon="list-check", size="sm")) + \
        g("minmax(0,1fr) 230px", left, summary) + '<div class="mt"></div>' + \
        callout("Notes (Interactions)", '<ul><li>All communication linked to this enquiry should be recorded here, including calls, emails, notes and follow-up actions.</li>'
                '<li>Keep interactions up to date to maintain a complete history and support timely follow-up and service coordination.</li></ul>')


def ec_interactions():
    return ec_record("Interactions", "Interactions", EC_TABS_8, ec_interactions_content())


def ec_add_interaction():
    form_ = (ov_head("chat", "Add Interaction", "Record a call, email, note or other communication for this enquiry.", EC["8"]) +
             '<div class="ovb">' +
             fld("Interaction Type", type_btns([("phone", "Phone Call"), ("mail", "Email"), ("file", "Note"), ("calendar", "Meeting"), ("chat", "Other")], "Phone Call"), req=True) +
             fld("Subject", inp("Follow up – OT appointment and funding"), req=True) +
             g("1fr 1fr", fld("Date &amp; Time", inp("27 Nov 2026, 4:20 PM", icon="calendar", icon_r="calendar"), req=True),
               fld("Direction", sel_("Outbound", icon="arrow-r"), req=True)) +
             g("1fr 1fr", fld("Contact Method", sel_("Phone (0412 345 678)", icon="phone")), fld("Contact Person", sel_("Jordan Lee", icon="user"))) +
             fld("Interaction Details / Notes", ta("Followed up with Jordan to confirm the OT appointment, discussed available dates,\nand provided an update on his current SAH funding balance and next steps.", h="80px"), req=True) +
             '<div class="right small muted">0 / 2,000</div>' +
             fld("Outcome", type_btns([("check", "Completed"), ("arrow-r", "In Progress"), ("hourglass", "Waiting"), ("calendar", "Follow Up Required")], "Completed").replace("tbtns", "tbtns row4"), req=True) +
             '<div class="fu">%s%s%s</div>' % ('<b class="ink">Follow-Up (optional)</b>', cbx("Create follow-up task", True),
                                                g("1.6fr 1fr", fld("Follow-Up Task", inp("Confirm OT referral and send appointment details"), req=True),
                                                  fld("Due Date", inp("30 Nov 2026", icon_r="calendar"), req=True))) +
             '<div class="att">%s<b>Attachments</b> <span class="muted small">(optional)</span><span class="sp"></span>%s</div>' % (ic("clip"), btn("Attach File", None, icon="plus", size="sm")) +
             '</div><div class="ovf">%s%s</div>' % (btn("Cancel", EC["8"], size="lg"), btn("Save Interaction", EC["8"], "primary", size="lg")))
    return ec_record("Add Interaction", "Interactions", EC_TABS_8, ec_interactions_content(), overlay=overlay(form_, "drawer", "48%"))


EC_TABS_9 = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (3)", "Appointments (1)", "Fees & Invoices", "Documents (0)",
             "Internal Notes", "History"]


def reason_pill(t):
    icn, c = {"Funding / Budget": ("coins", "purple"), "Booking / Appointment": ("calendar", "blue")}[t]
    return pill(ic(icn) + " " + t, c, cls="lg")


def ec_linked_enquiries():
    rows = [[('<span class="row">%s<a class="lnk b" href="#">%s</a></span>' % (ic("file"), n)), t, reason_pill(r), st, pr, c, who, pill(rel, "gray", cls="lg"),
             '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more-v"))] for n, t, r, st, pr, c, who, rel in [
        ("ENQ-000755", "Funding budget review<br>and options", "Funding / Budget", pill(ic("check") + " Resolved", "green", cls="lg"),
         '<span class="sdot"></span>Low', "10 Nov 2026,<br>11:20am", "Sarah Chen", "Previous"),
        ("ENQ-000776", "Book OT assessment<br>and service plan", "Booking / Appointment", pill(ic("arrow-r") + " In Progress", "blue", cls="lg"),
         '<span class="sdot orange"></span>Medium', "18 Nov 2026,<br>2:15pm", "James Wu", "Related"),
        ("ENQ-000781", "Follow up on service<br>eligibility (SAH)", "Funding / Budget", pill(ic("hourglass") + " Waiting", "yellow", cls="lg"),
         '<span class="sdot orange"></span>Medium', "21 Nov 2026,<br>9:40am", "Sarah Chen", "Ongoing")]]
    content = tab_head("link", "Linked Enquiries (3)", "Other enquiries related to this client (e.g. previous, ongoing or related requests).",
                       btn("Link Enquiry", None, icon="plus") + menu_btn("Manage Links", [("link", "Link Enquiry", None), ("x", "Remove Link", None)], icon="settings")) + \
        '<div style="max-width:76%%">%s</div>' % mini_stats([("link", "blue", "3", "Total Linked Enquiries"), ("check", "green", "1", "Resolved"),
                                                             ("arrow-r", "blue", "1", "In Progress"), ("hourglass", "orange", "1", "Waiting")]) + \
        table(["Enquiry No.", "Enquiry Title", "%s(s)" % REASON, "Status", "Priority", "Created On", "Assigned To", "Relationship", "Actions"], rows, "v2t") + \
        '<div class="mt"></div>' + callout("Notes (Linked Enquiries)", '<ul><li>ENQ-000755: Completed funding review and advice (resolved).</li>'
                                           '<li>ENQ-000776: OT assessment booking in progress, awaiting provider confirmation.</li>'
                                           '<li>ENQ-000781: Waiting for additional information to confirm SAH eligibility.</li></ul>')
    return ec_record("Linked Enquiries", "Linked Enquiries", EC_TABS_9, content)


APPT_NEXT = card("Next Actions (Appointment)", "".join('<div class="na">%s<span>%s</span><small>%s Due: %s</small></div>' % (
    '<input type="checkbox">', t, ic("calendar"), d) for t, d in [
    ("Confirm appointment with Jordan (SMS / Email)", "28 Nov 2026"), ("Prepare OT referral and relevant documents", "01 Dec 2026"),
    ("Update funding and service booking after appointment", "03 Dec 2026")]), icon="list-check", hcls="plain", cls="sub")


def ec_appointments():
    row = [['<div class="row top">%s<span>02 Dec 2026<br>(Wed)<br>10:00 AM – 10:45 AM</span></div>' % ic("calendar"),
            pill(ic("user") + " Service Booking<br>(OT)", "purple", cls="lg"),
            '<ul class="dots"><li>Book an Occupational Therapy (OT) appointment at home.</li><li>Discuss current funding balance and budget options for ongoing services.</li></ul>',
            '<div class="row top">%s<span>Client\'s Home<br><small class="muted">(Home Visit)</small></span></div>' % ic("pin"),
            '<div class="kd">%s Jordan Lee <small class="muted">(Participant)</small><br>%s Sarah Chen <small class="muted">(Care Manager)</small></div>' % (ic("user"), ic("user")),
            pill(ic("arrow-r") + " Upcoming", "blue", cls="lg"), '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more-v"))]]
    details = card("Appointment Details", kv([("Appointment Type", "Service Booking (OT)"), ("Date &amp; Time", "02 Dec 2026, 10:00 AM – 10:45 AM"),
                                              ("Location / Mode", "Client's Home (Home Visit)"), ("Purpose", "Book OT appointment and discuss funding and budget."),
                                              ("Status", pill(ic("arrow-r") + " Upcoming", "blue")), ("Created By", "Sarah Chen on 25 Nov 2026, 3:40pm"),
                                              ("Last Updated", "Sarah Chen on 25 Nov 2026, 3:40pm")], k="130px"), icon="calendar", hcls="plain", cls="sub")
    content = tab_head("calendar", "Appointments (1)", "All appointments related to this enquiry (e.g. assessment, service booking, review, follow up).",
                       btn("Schedule Appointment", None, icon="plus")) + \
        mini_stats([("calendar", "blue", "1", "Total Appointments"), ("check", "green", "0", "Completed"), ("arrow-r", "blue", "1", "Upcoming"),
                    ("x", "gray", "0", "Cancelled"), ("calendar", "purple", "02 Dec 2026, 10:00 AM", "Next Appointment")]).replace(
            '<b>02 Dec 2026, 10:00 AM</b><small>Next Appointment</small>', '<small>Next Appointment</small><b class="sm">02 Dec 2026, 10:00 AM</b>') + \
        table(["Date &amp; Time", "Appointment Type", "Purpose / Details", "Location / Mode", "Attendees", "Status", "Actions"], row, "v2t") + \
        '<div class="mt"></div>' + g("1fr 1fr", details, APPT_NEXT)
    return ec_record("Appointments", "Appointments", EC_TABS_9, content)


EST_JL = ENE + "3.html"


def ec_estimates():
    lst = card(None, '<div class="row">%s<a class="ibtn" href="#">%s</a></div>' % (inp("", "Search estimates...", icon="search"), ic("filter")) +
               '<a class="elist on" href="%s">%s<div><b>EST-000156</b> %s<small>Occupational Therapy &amp; Additional Services</small><small>Created: 25 Nov 2026, 4:05pm</small></div>%s</a>' % (
                   L(EST_JL), ic("calc"), pill("Draft", "purple"), ic("chev-r")))
    items = [["1", "<b>Occupational Therapy – Home Visit</b><small>OT-HV-001</small>", pill(ic("stetho") + " Clinical", "purple"), "Hour", "4.00", "$180.00", "$720.00", ic("more-v")],
             ["2", "<b>Occupational Therapy – Assessment &amp; Report</b><small>OT-AS-001</small>", pill(ic("stetho") + " Clinical", "purple"), "Each", "1.00", "$600.00", "$600.00", ic("more-v")],
             ["3", "<b>Home Care – Personal Care</b><small>PC-001</small>", pill(ic("user") + " Daily Living", "blue"), "Hour", "8.00", "$455.00", "$3,640.00", ic("more-v")]]
    detail = card(None, '<div class="row">%s<div><div class="row"><b class="eh-n">Estimate: EST-000156</b>%s</div><small>Occupational Therapy &amp; Additional Services</small></div></div>' % (
        '<span class="th2-ic">%s</span>' % ic("calc"), pill("Draft", "purple")) +
        '<div class="emeta">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in [
            ("user", "Client", "Jordan Lee (CL-000458)"), ("home", "Program", "Support at Home (SAH)"), ("calendar", "Estimate Date", "25 Nov 2026"),
            ("calendar", "Valid To", "09 Dec 2026"), (None, "Status", pill("Draft", "purple"))]) +
        '<div class="fsnap four"><div class="blue">%s<span><small>Total Estimate</small><b>$4,960.00</b></span></div><div class="orange">%s<span><small>Client Contribution</small><b>$0.00</b></span></div>'
        '<div class="green">%s<span><small>NDIA / SAH Funding</small><b>$4,960.00</b></span></div><div class="blue">%s<span><small>Funding Balance (After)</small><b>$9,320.00</b></span></div></div>' % (
            ic("layers"), ic("calendar"), ic("card"), ic("pie")) +
        '<b class="ink small" style="display:block;margin:10px 0 4px">%s Service Items (3)</b>' % ic("list") +
        table(["#", "Service", "Category", "Unit", "Qty", "Unit Price", "Amount", ""], items, "v2t compact") +
        '<div class="g mt" style="--cols:1.3fr 1fr">%s%s</div>' % (
            callout("Estimate Notes", '<ul><li>Based on current SAH funding and service rates as at 25 Nov 2026.</li><li>Services and hours are indicative and can be adjusted after client discussion.</li></ul>'),
            '<dl class="kv tot">%s</dl>' % "".join("<dt>%s</dt><dd>%s</dd>" % (k, v) for k, v in [
                ("Total Estimate", "<b>$4,960.00</b>"), ("Client Contribution", "$0.00"), ("NDIA / SAH Funding", "<b>$4,960.00</b>")])))
    content = tab_head("calc", "Estimates (1)", "Service costings and funding forecast for this enquiry.",
                       btn("Create Estimate", ENE + "1.html", icon="plus") + btn("Link Existing Estimate", None, icon="link") +
                       menu_btn("More", [("download", "Export", None)])) + g("280px minmax(0,1fr)", lst, detail)
    return ec_record("Estimates", "Estimates", EC_TABS_FULL, content,
                     "View and manage enquiry details, interactions, appointments, estimates, documents and history.")


def ec_documents():
    docs = [("file-pdf", "OT Referral – Jordan Lee.pdf", ("Referral", "green"), "PDF", "324 KB", "25 Nov 2026, 3:42pm"),
            ("file-pdf", "SAH Assessment Summary.pdf", ("Assessment", "purple"), "PDF", "1.2 MB", "25 Nov 2026, 3:45pm"),
            ("file-pdf", "Funding Balance – Client Enquiry.pdf", ("Correspondence", "blue"), "PDF", "286 KB", "25 Nov 2026, 3:50pm"),
            ("file", "Client ID – Medicare Card.jpg", ("Other", "gray"), "JPG", "412 KB", "25 Nov 2026, 3:52pm")]
    rows = [['<span class="row">%s<b>%s</b></span>' % (ic(i, "red" if i == "file-pdf" else "teal"), n), pill(c, col, cls="lg"), t, sz, on, "Sarah Chen",
             '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more-v"))] for i, n, (c, col), t, sz, on in docs]
    content = tab_head("folder", "Documents (4)", "All documents related to this enquiry (e.g. referral, assessments, quotes, correspondence).",
                       btn("Upload Document", None, icon="plus") + menu_btn("Manage Folders", [("folder", "New Folder", None)], icon="folder")) + \
        mini_stats([("file", "blue", "4", "Total Documents"), ("file", "green", "1", "Referral"), ("clipboard", "purple", "1", "Assessment"),
                    ("file", "blue", "1", "Correspondence"), ("file", "gray", "1", "Other")]) + \
        table(["Document Name", "Category", "File Type", "Size", "Uploaded On", "Uploaded By", "Actions"], rows, "v2t", check=True) + '<div class="mt"></div>' + \
        callout("Notes (Documents)", '<ul><li>Key documents for OT booking and funding review are stored here.</li><li>All documents are enquiry-related and visible to the care team.</li></ul>')
    tabs = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (3)", "Appointments (1)", "Fees & Invoices", "Documents (4)",
            "Internal Notes", "History"]
    return ec_record("Documents", "Documents", tabs, content)


TAG_COLORS = {"Update": "blue", "Action": "purple", "Follow Up": "green", "Funding": "yellow", "Clinical": "blue", "Other": "gray",
              "Appointment": "purple"}
TAG_ICONS = {"Update": "calendar", "Appointment": "calendar", "Funding": "coins", "Follow Up": "chat", "Other": "info"}


def note_composer(placeholder, tags, counter="0 / 2,000"):
    return ('<div class="ncomp">%s<div style="flex:1">%s<div class="row wrap mt-s">%s%s%s<span class="sp"></span><span class="small muted">%s</span>%s</div></div></div>') % (
        av("SC", "blue"), inp("", placeholder), '<span class="row small">%s Attach File</span>' % ic("clip"), '<span class="row small">%s Add Tag</span>' % ic("tag"),
        "".join(pill(t, TAG_COLORS.get(t, "gray"), cls="round") for t in tags), counter, btn("Save Note", None, "gray"))


def ec_notes():
    notes = [("OT appointment booked", "Booked OT home visit for 02 Dec 2026, 10:00 AM – 10:45 AM.<br>Client confirmed the time and address. Appointment details sent via SMS and email.",
              ["Update", "Appointment"], "25 Nov 2026, 3:55pm"),
             ("Funding and budget discussion", "Discussed current SAH funding balance and available service options.<br>Client is considering additional OT sessions pending assessment outcome.",
              ["Funding", "Follow Up"], "25 Nov 2026, 3:40pm"),
             ("Initial enquiry received", "Client enquired about booking an OT appointment at home and requested<br>advice on his current funding balance and budget options.",
              ["Other"], "25 Nov 2026, 3:25pm")]
    rows = [['<div class="row top">%s<div><b>%s</b><small class="dark">%s</small></div></div>' % (ic("file"), t, b),
             '<div class="stack tags">%s</div>' % "".join(pill(ic(TAG_ICONS.get(x, "tag")) + " " + x, TAG_COLORS.get(x, "gray")) for x in tags),
             '<span class="row">%s Sarah Chen</span>' % av("SC", "sm slate"), d,
             '<div class="row"><a class="ibtn" href="#">%s</a><a class="ibtn" href="#">%s</a></div>' % (ic("pencil"), ic("trash"))] for t, b, tags, d in notes]
    content = tab_head("file", "Internal Notes (3)", "Private notes for the care team only. Not visible to the client.",
                       sel_("All Notes", w="180px") + btn("Add Internal Note", None, icon="plus")) + \
        note_composer("Add an internal note (e.g. update, action, discussion, reminder)...", ["Update", "Action", "Follow Up", "Funding", "Clinical", "Other"]) + \
        table(["Note", "Tags", "Created By", "Date &amp; Time", "Actions"], rows, "v2t") + '<div class="mt"></div>' + \
        callout("Note", '<ul><li>Internal notes are for ATS Pro Care staff only and will not be shared with the client.</li>'
                '<li>Use tags to categorise notes (e.g. Update, Action, Follow Up, Funding, Clinical).</li></ul>')
    tabs = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (3)", "Appointments (1)", "Fees & Invoices", "Documents (4)",
            "Internal Notes (3)", "History"]
    return ec_record("Internal Notes", "Internal Notes", tabs, content)


ACT_COLORS = {"Appointment Added": ("calendar", "purple"), "Document Added": ("file", "blue"), "Internal Note Added": ("file", "purple"),
              "Interaction Added": ("chat", "blue"), "Enquiry Created": ("plus-circle", "green")}


def ec_history():
    acts = [("25 Nov 2026, 3:55 pm", "Appointment Added", "OT appointment scheduled for 02 Dec 2026, 10:00 AM – 10:45 AM", "Home visit – OT"),
            ("25 Nov 2026, 3:52 pm", "Document Added", "Client ID – Medicare Card.jpg (412 KB)", "Client identification"),
            ("25 Nov 2026, 3:50 pm", "Document Added", "Funding Balance – Client Enquiry.pdf (286 KB)", "Current SAH funding balance"),
            ("25 Nov 2026, 3:45 pm", "Document Added", "SAH Assessment Summary.pdf (1.2 MB)", "Recent assessment summary"),
            ("25 Nov 2026, 3:42 pm", "Document Added", "OT Referral – Jordan Lee.pdf (324 KB)", "OT referral from GP"),
            ("25 Nov 2026, 3:40 pm", "Internal Note Added", "Funding and budget discussion", "Discussed SAH funding balance and options."),
            ("25 Nov 2026, 3:25 pm", "Internal Note Added", "Initial enquiry received", "Client enquiry about OT and funding."),
            ("25 Nov 2026, 3:25 pm", "Interaction Added", "Phone call (Inbound) – OT booking and funding advice", "Discussed needs and next steps."),
            ("25 Nov 2026, 3:25 pm", "Enquiry Created", "Enquiry ENQ-000789 created", "Book service appointment &amp; funding / budget advice.")]
    rows = [[d, pill(ic(ACT_COLORS[t][0]) + " " + t, ACT_COLORS[t][1], cls="lg"), det, '<span class="row">%s Sarah Chen</span>' % av("SC", "sm slate"), n]
            for d, t, det, n in acts]
    content = tab_head("history", "History (Audit Log)", "A record of all key actions, updates and changes for this enquiry.",
                       sel_("All Activity Types", w="170px") + sel_("All Users", w="170px") + inp("From – To", icon="calendar", w="200px")) + \
        mini_stats([("clipboard", "blue", "14", "Total Activities"), ("plus-circle", "green", "1", "Created"), ("pencil", "blue", "3", "Updated"),
                    ("chat", "purple", "1", "Interaction Added"), ("calendar", "blue", "1", "Appointment Added"), ("file", "blue", "4", "Documents Added"),
                    ("file", "purple", "3", "Internal Notes Added")]).replace('class="mstats"', 'class="mstats sm7"') + \
        table(["Date &amp; Time", "Activity", "Details", "By", "Notes"], rows, "v2t compact") + \
        '<div class="row between mt-s"><span class="small">Showing 9 of 14 activities</span><div class="pages">%s</div></div>' % (
            '<span>%s</span><span class="on">1</span><span>2</span><span>%s</span>' % (ic("chev-l"), ic("chev-r")))
    tabs = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (3)", "Appointments (1)", "Fees & Invoices", "Documents (4)",
            "Internal Notes (3)", "History"]
    return ec_record("History", "History", tabs, content)


def workflow_steps(steps, broker=True):
    """Workflow card whose lower stages are given: (label, state) with state '' | 'done' | 'on'."""
    new = "New Record<br>(Client / Broker /<br>Supplier)" if broker else "New Record<br>(Client / Supplier)"
    out = ['<div class="wf"><div class="wf-b">New Enquiry</div>', _FORK,
           '<div class="wf-two"><div class="wf-b green">Existing Record<br>(Client / Supplier)</div><div class="wf-b purple">%s</div></div>' % new, _JOIN]
    for i, (lab, st) in enumerate(steps):
        if i:
            out.append(_DOWN)
        out.append('<div class="wf-b wide %s">%s%s</div>' % (st, ic("check-circle") if st == "done" else "", lab))
    out.append("</div>")
    return card("Enquiry Workflow", "".join(out), icon="sitemap", hcls="plain", cls="side")


# ---------------------------------------------------------------------------
# Existing Supplier — ABC Care Services (SUP-000128), ENQ-000478
# ---------------------------------------------------------------------------
ES = {k: EES + "%s.html" % k for k in [str(n) for n in range(1, 16)]}
ES_STEPS = [ES["1"], ES["2"], ES["3"], ES["4"], ES["5"]]
ABC_KEY = [("Supplier", "building", "ABC Care Services"), ("Supplier ID", "id", "SUP-000128"), ("ABN", None, "12 345 678 901"),
           ("Status", None, status_dot("<b>Active</b>"))]
ABC_STRIP = dict(icon="building", name="ABC Care Services", badge="Existing Supplier",
                 meta=[("user", "Supplier ID: SUP-000128"), ("calendar", "ABN: 12 345 678 901"), ("phone", "02 9876 5432"),
                       ("mail", "accounts@abccare.com.au"), (None, status_dot("Status: <b>Active</b>"))],
                 right=pill("Categories: Service Provider", "purple", "home"))
ES_REASONS_SEL = card("Selected %ss" % REASON, '<div class="selt">%s</div>' % "".join(
    '<div class="selt-r %s">%s<b>%s</b>%s</div>' % (c, ic(i), t, ic("x")) for i, t, c in [
        ("handshake", "Service Provision / Delivery", "blue"), ("coins", "Pricing / Rates", "purple")]), icon="calendar", hcls="plain", cls="side")
SUP_TILES = [("handshake", "blue", "Service Provision /<br>Delivery", "Enquiry about supplier services, availability, capacity or delivery."),
             ("coins", "orange", "Pricing /<br>Rates", "Enquiry about service rates, price changes, quotations or variations."),
             ("file", "red", "Commercial<br>Agreement", "Create, amend, renew or discuss a commercial agreement / terms."),
             ("receipt", "blue", "Invoice /<br>Payment", "Enquiry about an invoice, payment status, credit note or remittance."),
             ("users", "orange", "Supplier Details /<br>Profile Update", "Update contact details, bank details, insurance or business information."),
             ("shield", "green", "Compliance /<br>Quality", "Enquiry about insurance, accreditation, policies or compliance documents."),
             ("megaphone", "orange", "Performance /<br>Feedback", "Provide feedback, raise a concern or discuss service performance."),
             ("calendar", "blue", "Scheduling /<br>Roster Alignment", "Enquiry about service scheduling, coverage or workforce alignment."),
             ("file", "blue", "Documents /<br>Information", "Request or provide documents, reports or general information."),
             ("chat", "purple", "General Enquiry", "Other supplier enquiry not listed above (e.g. new service, partnership, expression of interest).")]


def es_search():
    return enquiry_search("supplier", True)


def es_verify():
    a_ = card("A. Contact Details (Enquirer)", stack(
        fld("Contact Name", inp("Lisa Martin"), req=True), fld("Phone", inp("02 9876 5432", icon="phone"), req=True),
        fld("Email", inp("lisa.martin@abccare.com.au", icon="mail"), req=True), fld("Preferred Contact Method", sel_("Phone", icon="phone")),
        fld("Best Contact Time", sel_("Morning (9:00am - 12:00pm)", icon="clock"))), icon="user", hcls="plain", cls="sub")
    b_ = card("B. Identity Verification", stack(
        fld("Verification Method", sel_("Email Verification", icon="mail") + '<div class="ddl">%s</div>' % "".join(
            '<span class="%s">%s%s</span>' % ("on" if i == 0 else "", ic(icn), t) for i, (icn, t) in enumerate([
                ("mail", "Email Verification"), ("chat", "SMS Verification (One-Time Code)"), ("phone", "Callback Verification"), ("id", "ID / Account Details Check")])), req=True),
        '<div class="small"><b class="ink">Verification Details</b><p style="margin:3px 0">Verification link sent to <b>lisa.martin@abccare.com.au</b><br>(Verified at 28 Nov 2026, 10:14am)</p></div>',
        '<div class="small"><b class="ink">Verification Result</b></div>',
        callout("Identity Verified", "Email verified at 28 Nov 2026, 10:14am.", "ok", "check-circle")), icon="id", hcls="plain", cls="sub")
    c_ = card("C. Authority to Enquire", stack(
        fld("Authority Type", sel_("Supplier Representative", icon="user"), req=True), fld("Role / Position", inp("Accounts Manager"), req=True),
        fld("Authority Evidence", inp("Supplier_Authority_Email.pdf (284KB)", icon="file-pdf", icon_r="x")),
        callout("Authority Confirmed", "Enquirer is authorised to make enquiries on behalf of ABC Care Services.", "ok", "check-circle")),
        icon="shield", hcls="plain", cls="sub")
    d_ = card("D. Verification Summary", verify_summary([
        ("id", "Identity", tick("Verified") + "<br>(Email)", "green"), ("phone", "Contact Details", tick("Confirmed"), "green"),
        ("users", "Relationship", "Supplier<br>Representative", "purple"), ("shield", "Authority", tick("Confirmed") + "<br>(Email)", "green"),
        ("file", "Evidence", tick("Provided"), "green")]), icon="clipboard", hcls="plain", cls="sub")
    main = rec_strip(ABC_STRIP) + card(None, section_head("shield", "Verify Contact / Authority",
                                                           "Confirm the enquirer's identity, their relationship to the supplier and their authority to make this enquiry.") +
                                        g("1fr 1fr 1fr", a_, b_, c_) + '<div class="mt"></div>' + d_) + \
        foot(btn("Back to Search", ES["1"], size="lg", icon="arrow-l"), btn("Next: %s" % REASON, ES["3"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 2, ES_STEPS), key_info(ABC_KEY),
            guidance("Verification Guidance", ["Confirm the enquirer's contact details.", "Verify the enquirer's identity (e.g. email or SMS verification, callback).",
                                               "Confirm their relationship to the supplier (e.g. supplier representative, director).",
                                               "Obtain and record evidence of their authority to make this enquiry (e.g. email, agreement, or authorisation letter)."], "pin"),
            workflow()]
    return wizard_page("New Enquiry — Verify Contact / Authority", EC_CRUMBS, EC_SUB, 2, main, side, ES_STEPS)


def es_reason():
    rows = [("handshake", "blue", "Service Provision /<br>Delivery", fld("Enquiry Sub-Type", sel_("Service Availability"), req=True),
             fld("Preferred Date / Range", '<div class="inp">%s<span class="blue">From</span> 02 Oct 2026 &nbsp;–&nbsp; <span class="blue">To</span> 09 Oct 2026</div>' % ic("calendar")),
             fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True)),
            ("coins", "purple", "Pricing /<br>Rates", fld("Enquiry Sub-Type", sel_("Rate Review / Price Change"), req=True),
             fld("Topic", sel_("Home Care Services Rates")), fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True))]
    sel_rows = "".join('<div class="selrow"><div class="sr-name %s">%s<b>%s</b></div>%s%s%s<a class="sr-del" href="#">%s</a></div>' % (
        c, ic(i), t, f1, f2, f3, ic("trash")) for i, c, t, f1, f2, f3 in rows)
    selected = card("Selected %ss <small>(2)</small>" % REASON, sel_rows +
                    '<div class="row top mt">%s<div style="flex:1"><b class="small ink">Enquiry Summary</b> <span class="muted small">(optional)</span>%s</div></div>' % (
                        ic("chat"), ta("Please confirm availability for additional Support at Home (SAH) hours from next week and provide an updated rate for domestic assistance and personal care services.", count="138 / 1000")),
                    icon="list", sub="Provide key details for each selected enquiry reason.", acts=btn("Add Another %s" % REASON, None, icon="plus", size="sm"), hcls="plain", cls="sub")
    main = rec_strip(ABC_STRIP) + card(None, section_head("layers", "Step 3: %s" % REASON,
                                                           "Select one or more main reasons for this enquiry. The enquiry can include multiple reasons (e.g. service, contract and billing).") +
                                        '<p class="small b ink" style="margin:6px 0">A. Select %s(s) (multiple selection)</p>' % REASON + reason_tiles({0, 1}, SUP_TILES) +
                                        '<div class="mt"></div>' + selected) + \
        foot(btn("Back: Verify Contact / Authority", ES["2"], size="lg", icon="arrow-l"), btn("Next: Enquiry Details", ES["4"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 3, ES_STEPS), key_info(ABC_KEY), ES_REASONS_SEL,
            workflow_steps([("Verify Contact / Authority", "done"), ("Dynamic %s" % REASON, ""), ("Capture Enquiry", "")]) .replace(
                '</div></section>', '<div class="wf-chain"><span>New</span>→<span>Assigned</span>→<span>In Progress</span>→<span>Waiting</span></div></div></section>', 1)]
    return wizard_page("New Enquiry — %s" % REASON, EC_CRUMBS, EC_SUB, 3, main, side, ES_STEPS)


def acc(icon, color, title, body):
    return '<div class="acc %s"><div class="acc-h">%s<b>%s</b>%s</div><div class="acc-b">%s</div></div>' % (color, ic(icon), title, ic("chev-d"), body)


def es_details():
    svc = acc("handshake", "blue", "Service Provision / Delivery", form([
        fld("Enquiry Sub-Type", sel_("Service Availability"), req=True), fld("Service Area / Program", sel_("Support at Home (SAH)"), req=True),
        fld("Service / Item", sel_("Domestic Assistance"), req=True),
        fld("Enquiry Details", ta("Please confirm availability for additional Support at Home (SAH) hours from next week.", count="78 / 1000"), req=True, span=3)]))
    price = acc("coins", "purple", "Pricing / Rates", form([
        fld("Enquiry Sub-Type", sel_("Rate Review / Price Change"), req=True), fld("Price Type", sel_("Service Rate"), req=True),
        fld("Effective From <span class=\"opt\">(Optional)</span>", inp("02 Oct 2026", icon="calendar")),
        fld("Current Rate <span class=\"opt\">(Optional)</span>", inp("68.00", pre="$", suf="per hour")),
        fld("Proposed Rate <span class=\"opt\">(Optional)</span>", inp("72.00", pre="$", suf="per hour")),
        fld("Variation % (Auto)", inp("+5.88%", ro=True)),
        fld("Enquiry Details", ta("Please provide an updated rate for Domestic Assistance, including any changes to terms or conditions.", count="102 / 1000"), req=True, span=3)]))
    summary = card("B. Enquiry Summary <small>(Optional)</small>", ta("Confirm service availability and provide an updated rate for Domestic Assistance under Support at Home (SAH).", count="109 / 1000"),
                   icon="file", hcls="plain", cls="sub")
    main = rec_strip(ABC_STRIP) + card(None, section_head("clipboard", "Step 4: Enquiry Details", "Provide key details for each selected enquiry reason.") +
                                        '<p class="b ink" style="margin:8px 0">A. Enquiry Details for Selected Reasons (2)</p>' + svc + price + '<div class="mt"></div>' + summary) + \
        foot(btn("Back: %s" % REASON, ES["3"], size="lg", icon="arrow-l"), btn("Next: Review &amp; Create", ES["5"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 4, ES_STEPS), key_info(ABC_KEY), ES_REASONS_SEL,
            guidance("Enquiry Guidance", ["Provide the key details for each selected enquiry reason.", "Include relevant dates, services, and pricing information (if applicable).",
                                          "Ensure the information is clear and specific to help the supplier respond."], "question"),
            workflow_steps([("Verify Contact / Authority", "done"), (REASON, "done"), ("Enquiry Details", "on")])]
    return wizard_page("New Enquiry — Enquiry Details", EC_CRUMBS, EC_SUB, 4, main, side, ES_STEPS)


def rv_sect(icon, color, title, body):
    return '<div class="rvs %s"><div class="rvs-h">%s<b>%s</b><a class="lnk" href="#">%s Edit</a></div><div class="rvs-b">%s</div></div>' % (
        color, ic(icon), title, ic("pencil"), body)


def kvc(items, n=3):
    return '<div class="kvc" style="--n:%d">%s</div>' % (n, "".join('<div><small>%s</small>%s</div>' % (k, v) for k, v in items))


def es_review():
    main = rec_strip(ABC_STRIP) + card(None, section_head("clipboard", "Step 5: Review &amp; Create", "Review all the information below, then create the enquiry.") +
                                        rv_sect("file", "", "A. Enquiry Overview", kvc([
                                            ("Supplier", "ABC Care Services<br><span class=\"muted small\">SUP-000128</span>"),
                                            ("%s(s)" % REASON, pill(ic("handshake") + " Service Provision / Delivery", "blue") + " " + pill(ic("coins") + " Pricing / Rates", "orange")),
                                            ("Priority", '<span class="sdot orange"></span>Medium')])) +
                                        rv_sect("handshake", "blue", "B. Service Provision / Delivery Details", kvc([
                                            ("Enquiry Sub-Type", "Service Availability"), ("Service Area / Program", "Support at Home (SAH)"), ("Service / Item", "Domestic Assistance")]) +
                                                '<div class="mt-s"><small class="b">Enquiry Details</small><p class="small" style="margin:2px 0">Please confirm availability for additional Support at Home (SAH) hours from next week.</p></div>') +
                                        rv_sect("coins", "purple", "C. Pricing / Rates Details", kvc([
                                            ("Enquiry Sub-Type", "Rate Review / Price Change"), ("Price Type", "Service Rate"), ("Effective From", ic("calendar") + " 02 Oct 2026"),
                                            ("Current Rate", "$ 68.00 &nbsp;per hour"), ("Proposed Rate", "$ 72.00 &nbsp;per hour"), ("Variation %", "+5.88%")]) +
                                                '<div class="mt-s"><small class="b">Enquiry Details</small><p class="small" style="margin:2px 0">Please provide an updated rate for Domestic Assistance, including any changes to terms or conditions.</p></div>') +
                                        rv_sect("file", "", "D. Enquiry Summary", '<p class="small" style="margin:0">Confirm service availability and provide an updated rate for Domestic Assistance under Support at Home (SAH).</p>')) + \
        foot(btn("Back: Enquiry Details", ES["4"], size="lg", icon="arrow-l"), btn("Create Enquiry", ES["6"], "primary", size="lg", icon="check"))
    side = [vprogress("Enquiry Progress", WIZ, 5, ES_STEPS), key_info(ABC_KEY), ES_REASONS_SEL,
            workflow_steps([("Verify Contact / Authority", "done"), (REASON, "done"), ("Enquiry Details", "done"), ("Review &amp; Create", "on")])]
    return wizard_page("New Enquiry — Review &amp; Create", EC_CRUMBS, EC_SUB, 5, main, side, ES_STEPS)


def es_created():
    banner = ('<div class="okbanner">%s<div><h2>Enquiry Created Successfully</h2><p>The enquiry has been created and is now in <b>Assigned</b> status.</p></div>'
              '<div class="okb-box">%s<div><small>Enquiry No.</small><b>ENQ-000478</b></div></div>'
              '<div class="okb-box">%s<div><small>Status</small>%s</div></div></div>') % (
        '<span class="ib green lg">%s</span>' % ic("check"), ic("clipboard"), ic("layers"), pill("Assigned", "purple", cls="lg"))
    summ = ('<div class="esum"><div><small>Enquiry Title</small><b>Service rate review – Domestic Assistance</b></div>'
            '<div>%s<span><small>Created On</small>28 Nov 2026, 10:14am</span></div><div>%s<span><small>Created By</small>Sarah Chen</span></div>'
            '<div><span class="sdot orange"></span><span><small>Priority</small><b>Medium</b></span></div></div>') % (ic("calendar"), ic("user"))
    contact = card("Supplier &amp; Contact Details", kv([("Supplier Name", "ABC Care Services"), ("Supplier ID", "SUP-000128"), ("ABN", "12 345 678 901"),
                                                        ("Contact Name", "James Carter"), ("Position", "Operations Manager"), ("Phone", ic("phone") + " 02 9876 5432"),
                                                        ("Email", ic("mail") + " accounts@abccare.com.au")], k="100px", cls="lines icons"), icon="user", hcls="plain", cls="sub")
    reasons = card("%s(s)" % REASON, '<div class="row wrap">%s%s</div>' % (
        pill(ic("handshake") + " Service Provision / Delivery " + ic("check-circle"), "blue", cls="lg"),
        pill(ic("coins") + " Pricing / Rates " + ic("check-circle"), "purple", cls="lg")), icon="layers", hcls="plain", cls="sub")
    req = card("Request Details", '<div class="rq">%s<div><b>Service Provision / Delivery</b><small>Continued provision of Domestic Assistance under Support at Home (SAH).</small></div></div>'
               '<div class="rq">%s<div><b>Pricing / Rates</b><small>Rate review for Domestic Assistance (SERV-DA001).</small></div></div>'
               '<div class="ratebox">%s</div><div class="note2"><b>Note:</b> Rate change subject to approval and updated agreement.</div>' % (
                   ic("handshake"), ic("coins"), "".join('<div><small>%s</small><b>%s</b></div>' % (k, v) for k, v in [
                       ("Current Rate", "$ 68.00 <span>per hour</span>"), ("Proposed Rate", "$ 72.00 <span>per hour</span>"), ("Variation", "+5.88%"),
                       ("Effective From", ic("calendar") + " 02 Dec 2026")])), icon="calendar", hcls="plain", cls="sub")
    notes = card(None, '<div class="row top">%s<div><b class="ink">Notes / Request Details</b><p class="small" style="margin:4px 0 0">ABC Care Services has requested a rate review for Domestic Assistance from $68.00/hour to $72.00/hour (+5.88%%) effective 02 Dec 2026.<br>Please review, confirm the rate change and update the commercial agreement if approved.</p></div></div>' % ic("file"))
    main = rec_strip(ABC_STRIP) + banner + card("Enquiry Summary", summ + g("1fr 1fr", contact, stack(reasons, req)), icon="clipboard",
                                                acts=btn("View Enquiry", ES["7"], icon_r="ext", size="sm"), hcls="plain") + '<div class="mt"></div>' + notes + \
        foot(btn("Create Another Enquiry", NEWENQ, size="lg", icon="arrow-l"), btn("Go to Enquiry Record", ES["7"], "primary", size="lg", icon_r="arrow-r"))
    created = key_info([("Enquiry No.", None, "ENQ-000478"), ("Supplier", "building", "ABC Care Services"), ("Supplier ID", "id", "SUP-000128"),
                        ("ABN", None, "12 345 678 901"), ("%ss" % REASON, "layers", "Service Provision, Pricing"),
                        ("Status", "layers", pill("Assigned", "purple")), ("Priority", None, '<span class="sdot orange"></span><b>Medium</b>'),
                        ("Created By", "user", "Sarah Chen"), ("Created On", "calendar", "28 Nov 2026, 10:14am")], "Enquiry Details (Created)")
    acts = card("Next Actions", stack(btn("View Enquiry", ES["7"], "primary", icon_r="ext", size="lg").replace('class="btn', 'class="btn block'),
                                      *[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
                                          ("users", "Assign to Team / Care Manager", ES["7"]), ("chat", "Add Interaction / Note", ES["8"]),
                                          ("calendar", "Schedule Follow-up", ES["11"]), ("file", "Update Agreement (if approved)", M2_CA)]]),
                icon="bolt", color="yellow", hcls="plain", cls="side")
    side = [vprogress("Enquiry Progress", WIZ, 5, ES_STEPS, final=True), created, acts]
    return wizard_page("Create Enquiry — ENQ-000478 created", EC_CRUMBS, EC_SUB, 5, main, side, ES_STEPS, head_title="Create Enquiry")


def record_page(title, crumb, desc, strip, bar, tabs, active, targets, content, acts, title_pills="", overlay="", head_title="Enquiry Record"):
    head = page_head(head_title + title_pills, desc, "clipboard", acts)
    body = crumbs([("Enquiries", HOME), (crumb, None)]) + head + strip + bar + btabs(tabs, active, targets) + \
        '<div class="card tabpane">%s</div>' % content + overlay
    return app2(title, body)


def wsteps2(states):
    """Enquiry progress with dates: (label, state, date) state done|cur|todo"""
    icons = {"In Progress": "arrow-r", "Waiting": "pause", "Resolved": "check", "Closed": "flag"}
    out = []
    for lab, st, d in states:
        mark = ic("check") if st == "done" else (ic("user") if st == "cur" else ic(icons.get(lab, "circle")))
        out.append('<div class="ws2 %s"><i>%s</i><span>%s</span><small>%s</small></div>' % (st, mark, lab, d))
    return '<div class="wsteps2">%s</div>' % "".join(out)


ES_TARGETS = {"Overview": ES["7"], "Linked Clients": ES["8"], "Interactions": ES["9"], "Linked Enquiries": ES["10"], "Estimates": None,
              "Commercial Agreement": ES["11"], "Fees & Invoices": ES["12"], "Documents": ES["13"], "Internal Notes": ES["14"], "History": ES["15"]}
ES_BAR = enq_bar([("clipboard", "Enquiry No.", "ENQ-000478"), (None, "Enquiry Title", "Service rate review – Domestic Assistance"),
                  ("calendar", "Created On", "28 Nov 2026, 10:14am"), ("user", "Created By", "Sarah Chen"),
                  (None, "Priority", '<span class="sdot orange"></span>Medium')])
ABC_STRIP_REC = dict(ABC_STRIP, meta=ABC_STRIP["meta"][:4],
                     right='<div class="rs-rcol"><div>%s</div><div>%s</div></div>' % (pill("Categories: <b>Service Provider</b>", "purple", "home"),
                                                                                       status_dot("Status: <b>Active</b>")))
def ES_ACTS():
    return btn("Edit", None, icon="pencil") + btn("Add Interaction", ES["9"], icon="chat") + btn("Schedule Follow-up", None, icon="calendar") + \
    menu_btn("More", [("history", "View History", ES["15"]), ("file", "Documents", ES["13"])])
ES_DESC = "View and manage enquiry details, interactions, estimates, commercial agreement, documents and history."


def ES_ACTS_B():
    return btn("Edit", None, icon="pencil") + btn("Add Interaction", ES["9"], icon="chat") + btn("Schedule Appointment", None, icon="calendar") + \
    menu_btn("More", [("history", "View History", ES["15"]), ("file", "Documents", ES["13"])])
ABC_STRIP_B = dict(ABC_STRIP_REC, icon=None, initials="AC",
                   right='<div class="rs-rcol"><div class="row">%s <a class="blue" href="#">%s</a></div><div>%s</div></div>' % (
                       pill("Category: <b>Service Provider</b>", "purple", "sitemap"), ic("ext"), status_dot("Status: <b>Active</b>")))


def es_record(title, active, tabs, content, desc=ES_DESC, overlay="", variant="a"):
    """variant a: number and status pills beside the title, Schedule Follow-up; b: plain title, Schedule Appointment, AC avatar."""
    if variant == "a":
        pills = ' <span class="hpills">%s%s</span>' % (pill("ENQ-000478", "blue", cls="lg"), pill("Assigned", "purple", cls="lg"))
    elif variant == "c":  # Status pill, Schedule Follow-up, AC avatar
        pills = ' <span class="hpills">%s</span>' % pill("Status: Assigned", "blue", cls="lg")
    else:  # b: Schedule Appointment; d: Schedule Follow-up — both plain title, AC avatar
        pills = ""
    strip = rec_strip(ABC_STRIP_REC if variant == "a" else ABC_STRIP_B).replace("card rstrip", "card rstrip white")
    return record_page("Enquiry Record ENQ-000478 — " + title, "Enquiry Record: ENQ-000478", desc, strip, ES_BAR, tabs, active, ES_TARGETS, content,
                       ES_ACTS_B() if variant == "b" else ES_ACTS(), pills, overlay)


def es_overview():
    over = card("Enquiry Overview", kv([
        ("%ss" % REASON, pill(ic("handshake") + " Service Provision / Delivery", "green", cls="lg") + " " + pill(ic("coins") + " Pricing / Rates", "orange", cls="lg")),
        ("Request Details", '<ul class="dots"><li>Rate review for Domestic Assistance (SERV-DA001) under Support at Home (SAH).</li>'
                            '<li>Proposed increase from $68.00/hour to $72.00/hour (+5.88%).</li></ul>'),
        ("Proposed Effective From", ic("calendar") + " 02 Oct 2026"), ("Applies To", ic("pin") + " Service: Domestic Assistance (SERV-DA001)"),
        ("Status", pill(ic("layers") + " Assigned", "purple", cls="lg"))], k="140px", cls="icons"), icon="info", hcls="plain", cls="sub")
    key = card("Key Information", '<div class="kinfo">%s</div>' % "".join(
        '<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i), k, v) for i, k, v in [
            ("home", "Program", "Support at Home (SAH)"), ("coins", "Current Rate", "$68.00 / hour"), ("coins", "Proposed Rate", "$72.00 / hour"),
            ("bars", "Variation", "+5.88%"), ("calendar", "Effective From", "02 Oct 2026")]), icon="folder", hcls="plain", cls="sub")
    est = card("Estimates", '<div class="lrow"><a class="lnk b" href="#">EST-000912</a>%s<span>Domestic Assistance – Rate Scenario</span><span>Updated: 28 Nov 2026</span>%s</div>' % (
        pill("Draft", "gray"), a("View " + ic("ext"), None, "lnk b")), icon="calc", hcls="plain", cls="sub")
    agr = card("Commercial Agreement", '<div class="lrow"><a class="lnk b" href="%s">AG-000256</a>%s<span>ABC Care Services – Service Agreement</span><span>Last Updated: 28 Nov 2026</span>%s</div>' % (
        L(ES["11"]), pill("Under Review", "yellow"), a("View " + ic("ext"), ES["11"], "lnk b")), icon="file", hcls="plain", cls="sub")
    nxt = card("Next Actions", "".join('<div class="na4"><input type="checkbox"><span>%s</span><small>%s Due: %s</small><small>%s Sarah Chen</small></div>' % (
        t, ic("calendar"), d, ic("user")) for t, d in [("Review proposed rate and impact", "02 Dec 2026"), ("Discuss with ABC Care Services (if required)", "02 Dec 2026"),
                                                        ("Update commercial agreement (if approved)", "05 Dec 2026")]),
               icon="list-check", acts=btn("Add Task", None, icon="plus", size="xs"), hcls="plain", cls="sub")
    prog = card("Enquiry Progress", wsteps2([("New", "done", "28 Nov"), ("Assigned", "cur", "28 Nov"), ("In Progress", "todo", ""), ("Waiting", "todo", ""),
                                              ("Resolved", "todo", ""), ("Closed", "todo", "")]), icon="calendar", hcls="plain", cls="sub")
    det = card("Enquiry Details", kv([("Assigned To", ic("user") + " Sarah Chen"), ("Team", ic("users") + " Care Services"),
                                      ("Target Response By", ic("calendar") + " 02 Dec 2026"), ("Priority", '<span class="sdot orange"></span>Medium')], k="150px", cls="icons"),
               icon="layers", hcls="plain", cls="sub")
    inter = card("Recent Interactions (2)", "".join('<div class="ri">%s<div><b>%s</b><p>%s</p></div><small>%s<br>%s<br>Sarah Chen</small></div>' % (
        '<span class="ib soft">%s</span>' % ic(i), t, d, w1, w2) for i, t, d, w1, w2 in [
        ("phone", "Rate Review Discussion (Phone)", "Discussed proposed rate increase to $72.00/hour (+5.88%) effective 02 Oct 2026. Supplier will review.", "28 Nov 2026", "10:45am"),
        ("mail", "Rate Review Proposal (Email)", "Sent rate review request and scenario to ABC Care Services for confirmation.", "28 Nov 2026", "10:20am")]),
        icon="chat", acts=a("View All", ES["9"], "lnk b small"), hcls="plain", cls="sub")
    content = g("1.45fr 1fr", stack(over, key, est, agr, nxt), stack(prog, det, inter))
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Estimates (1)", "Commercial Agreement (1)", "Fees & Invoices (0)", "Documents (3)",
            "Internal Notes (1)", "History"]
    return es_record("Overview", "Overview", tabs, content)


def es_linked_clients():
    data = [("JL", "Jordan Lee", "CL-000458", "Support at<br>Home (SAH)", "Domestic<br>Assistance", "Service<br>Provider", "12 Aug<br>2026", "27 Nov<br>2026", "Active", "Sarah<br>Chen"),
            ("MS", "Mary Smith", "CL-000123", "Support at<br>Home (SAH)", "Personal<br>Care", "Service<br>Provider", "05 Jul<br>2026", "26 Nov<br>2026", "Active", "John<br>Smith"),
            ("BC", "Ben Carter", "CL-000402", "Home Care<br>Package", "Domestic<br>Assistance", "Service<br>Provider", "18 Sep<br>2026", "24 Nov<br>2026", "Active", "Emily<br>Davis"),
            ("AA", "Amira Ali", "CL-000312", "NDIS", "Community<br>Access", "Approved<br>Supplier", "03 Oct<br>2026", "21 Nov<br>2026", "Pending Review", "Sarah<br>Chen"),
            ("DN", "David Nguyen", "CL-000245", "Support at<br>Home (SAH)", "Respite<br>Support", "Historical<br>Supplier", "14 Feb<br>2026", "08 Oct<br>2026", "Inactive", "Lisa<br>Wong")]
    colors = {"Active": "green", "Pending Review": "yellow", "Inactive": "gray"}
    rows = [['<span class="row">%s<b>%s</b></span>' % (av(i, "sm slate"), n), cid, p, s, lt, sd, ls, pill(status_dot(st, {"Active": "green", "Pending Review": "orange", "Inactive": "gray"}[st]), colors[st]),
             cm, '<span class="row blue">%s%s</span>' % (ic("ext"), ic("more"))] for i, n, cid, p, s, lt, sd, ls, st, cm in data]
    left = card("Linked Clients", '<div class="row wrap" style="gap:10px">%s%s%s%s%s</div>' % (
        inp("", "Search linked clients...", icon="search", w="190px"), fld("Program", sel_("All Programs")), fld("Service", sel_("All Services")),
        fld("Relationship Status", sel_("All Statuses")), btn("Link Client", None, "primary", icon="plus")) +
        table(["Client", "Client ID", "Program", "Service / Support", "Relationship<br>Type", "Start Date", "Last Service", "Status", "Care<br>Manager", "Actions"], rows, "v2t compact", sel=0),
        icon="users", sub="Clients currently linked to ABC Care Services for relevant services and delivery relationships.", hcls="plain", cls="sub")
    summary = card("Linked Client Summary", mini_stats([("users", "blue", "5", "Total Linked Clients"), ("check", "green", "3", "Active"),
                                                        ("hourglass", "orange", "1", "Pending Review"), ("minus", "gray", "1", "Inactive")]), icon="layers", hcls="plain", cls="sub")
    rel = card("Selected Relationship", key_info([("Client", "user", "Jordan Lee"), ("Client ID", "id", "CL-000458"), ("Program", "home", "Support at Home (SAH)"),
                                                  ("Primary Service", "layers", "Domestic Assistance"), ("Link Type", "link", "Service Provider"),
                                                  ("Start Date", "calendar", "12 Aug 2026"), ("Last Service", "calendar", "27 Nov 2026"), ("Care Manager", "user", "Sarah Chen"),
                                                  ("Current Relationship", None, pill(status_dot("Active"), "green"))]).split('<div class="card-b ">')[1].rsplit("</div></section>", 1)[0],
               icon="user", hcls="plain", cls="sub")
    notes = card("Relationship Notes", '<div class="ri2">%s<p>ABC Care Services currently delivers domestic assistance for Jordan Lee.</p></div>'
                 '<div class="ri2">%s<p>This supplier enquiry relates to a proposed rate review from $68.00/hour to $72.00/hour.</p></div>' % (ic("file"), ic("file")),
                 icon="chat", hcls="plain", cls="sub")
    quick = card("Quick Actions", '<div class="g" style="--cols:1fr 1fr">%s</div>' % "".join(btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
        ("user", "View Client", CB_OVERVIEW), ("file", "Open Service Agreement", M2_DASH), ("plus", "Add Linked Client", None), ("layers", "View Commercial Agreement", ES["11"])]),
        icon="bolt", hcls="plain", cls="sub")
    tabs = ["Overview", "Linked Clients", "Interactions (2)", "Linked Enquiries", "Appointments", "Estimates (1)", "Commercial Agreement (1)", "Fees & Invoices (0)",
            "Internal Notes (1)", "History"]
    return es_record("Linked Clients", "Linked Clients", tabs, g("minmax(0,1.75fr) 1fr", stack(left, summary), stack(rel, notes, quick)))


def es_interactions():
    rows = [("phone", "green", "Phone Call", "Rate review discussion", "28 Nov 2026,<br>10:45am", pill(ic("arrow-d") + " Inbound", "purple"), pill("Discussed", "green", cls="lg")),
            ("mail", "purple", "Email", "Rate review proposal sent", "28 Nov 2026,<br>10:20am", pill(ic("arrow-r") + " Outbound", "blue"), pill("Awaiting Response", "orange", cls="lg"))]
    trs = "".join('<div class="irow-top">%s</div>' % ('<span class="row">%s<b>%s</b></span><span>%s</span><span class="row">%s%s</span>%s<span class="row">%sSarah Chen</span>%s%s' % (
        '<span class="ib soft %s">%s</span>' % (c, ic(i)), t, s, ic("calendar"), d, dirn, ic("user"), oc, ic("more-v"))) for i, c, t, s, d, dirn, oc in rows)
    table_ = '<div class="card ilist"><div class="ihead"><span>Type</span><span>Subject</span><span>Date/Time</span><span>Direction</span><span>Logged By</span><span>Outcome</span><span>Actions</span></div>%s</div>' % trs
    sumn = g("1.4fr 1fr", card("Summary Notes", '<p class="small" style="margin:0">Discussed proposed increase for Domestic Assistance (SERV-DA001)<br>from $68.00/hour to $72.00/hour (+5.88%) effective 02 Oct 2026.<br>Followed up with email to ABC Care Services with formal proposal and rate scenario.</p>', icon="file", hcls="plain", cls="sub"),
             card("Related %ss" % REASON, '<div class="row wrap">%s%s</div>' % (pill("Service Provision / Delivery", "blue", cls="lg"), pill("Pricing / Rates", "purple", cls="lg")),
                  icon="tag", hcls="plain", cls="sub"))
    summary = card("Interaction Summary", '<div class="isum">%s</div>' % "".join(
        '<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i), k, v) for i, k, v in [
            ("calendar", "Last Contact", "28 Nov 2026, 10:20am"), ("phone", "Preferred Contact Method", "Email (accounts@abccare.com.au)"),
            ("calendar", "Next Follow-up Due", "02 Dec 2026")]) +
        '<div class="row mt-s"><b class="ink">%s Quick Actions</b></div>' % ic("bolt") +
        stack(*[btn(t, None, icon=i).replace('class="btn', 'class="btn block') for i, t in [
            ("plus", "Add Interaction"), ("mail", "Send Email"), ("phone", "Log Phone Call"), ("list-check", "Create Follow-up Task")]]), icon="bars", hcls="plain", cls="sub")
    left = mini_stats([("chat", "blue", "2", "Total Interactions"), ("phone", "green", "1", "Calls"), ("mail", "purple", "1", "Emails"),
                       ("file", "purple", "0", "Notes"), ("calendar", "blue", "28 Nov 2026, 10:20am", "Last Contact")]).replace(
        '<b>28 Nov 2026, 10:20am</b><small>Last Contact</small>', '<small>Last Contact</small><b class="sm">28 Nov 2026, 10:20am</b>') + '<div class="mt"></div>' + table_ + '<div class="mt"></div>' + sumn
    content = tab_head("chat", "Interactions (2)", "Track calls, emails, notes and follow-up communication for this enquiry.",
                       btn("Add Interaction", None, icon="plus", size="sm") + btn("Send Email", None, icon="mail", size="sm") +
                       btn("Log Phone Call", None, icon="phone", size="sm") + btn("Create Follow-up Task", None, icon="list-check", size="sm")) + \
        g("minmax(0,1fr) 230px", left, summary) + '<div class="mt"></div>' + \
        callout("Notes (Interactions)", '<ul><li>All communication linked to this enquiry should be recorded here, including calls, emails, notes and follow-up actions.</li>'
                '<li>Keep interactions up to date to maintain a complete history and support timely follow-up and commercial agreement updates.</li></ul>')
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Estimates (1)", "Commercial Agreement (1)", "Fees & Invoices (0)",
            "Documents (3)", "Internal Notes (1)", "History"]
    return es_record("Interactions", "Interactions", tabs, content)


ES_DESC_B = "View and manage enquiry details, interactions, appointments, documents and history."


def es_linked_enquiries():
    data = [("ENQ-000465", "Initial service expression<br>of interest", ("users", "purple", "Service Provision /<br>Delivery"), pill(ic("check") + " Resolved", "green", cls="lg"),
             '<span class="sdot"></span>Low', "20 Nov 2026,<br>9:30am", "Sarah Chen", "Previous"),
            ("ENQ-000471", "Domestic Assistance<br>service pricing enquiry", ("coins", "orange", "Pricing / Rates"), pill(ic("arrow-r") + " In Progress", "blue", cls="lg"),
             '<span class="sdot orange"></span>Medium', "25 Nov 2026,<br>11:05am", "James Wu", "Related"),
            ("ENQ-000455", "Service agreement<br>renewal – FY27", ("file", "purple", "Commercial /<br>Agreement"), pill(ic("hourglass") + " Waiting", "yellow", cls="lg"),
             '<span class="sdot orange"></span>Medium', "18 Nov 2026,<br>2:20pm", "Sarah Chen", "Ongoing")]
    rows = [['<span class="row">%s<a class="lnk b u" href="#">%s</a></span>' % (ic("file"), n), t, pill(ic(i) + " " + r, c, cls="lg"), st, pr, cr, who, pill(rel, "gray", cls="lg"),
             '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more-v"))] for n, t, (i, c, r), st, pr, cr, who, rel in data]
    content = tab_head("link", "Linked Enquiries (3)", "Other enquiries related to this supplier (e.g. previous, ongoing or related requests).",
                       btn("Link Enquiry", None, icon="plus") + menu_btn("Manage Links", [("link", "Link Enquiry", None)], icon="settings")) + \
        '<div style="max-width:76%%">%s</div>' % mini_stats([("link", "blue", "3", "Total Linked Enquiries"), ("check", "green", "1", "Resolved"),
                                                             ("arrow-r", "blue", "1", "In Progress"), ("hourglass", "orange", "1", "Waiting")]) + \
        table(["Enquiry No.", "Enquiry Title", "%s(s)" % REASON, "Status", "Priority", "Created On", "Assigned To", "Relationship", "Actions"], rows, "v2t") + \
        '<div class="mt"></div>' + callout("Notes (Linked Enquiries)", '<ul><li><b>ENQ-000465:</b> Earlier enquiry about initial interest in providing domestic assistance services (resolved).</li>'
                                           '<li><b>ENQ-000471:</b> Related enquiry on service pricing and proposed rate adjustment (in progress).</li>'
                                           '<li><b>ENQ-000455:</b> Linked for service agreement renewal for FY27 (waiting for supplier response).</li></ul>')
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Estimates (1)", "Commercial Agreement (1)", "Fees & Invoices (0)",
            "Documents (3)", "Internal Notes (1)", "History"]
    return es_record("Linked Enquiries", "Linked Enquiries", tabs, content)


def es_agreement():
    lst = card(None, '<div class="row top">%s<div><h3 class="h3s">Commercial Agreement (1)</h3><small>Manage commercial agreements, rate reviews and variations.</small></div></div>' % (
        '<span class="th2-ic">%s</span>' % ic("file")) + '<div class="row mt-s">%s<a class="ibtn" href="#">%s</a></div>' % (inp("", "Search agreements...", icon="search"), ic("filter")) +
        '<a class="elist on" href="#">%s<div><b>AG-000256</b> %s<small>Domestic Assistance - ABC Care Services</small><small>Updated: 28 Nov 2026, 10:30am</small></div>%s</a>' % (
            ic("file"), pill("Pending Variation", "yellow"), ic("chev-r")))
    tiles = '<div class="fsnap five">%s</div>' % "".join('<div class="%s">%s<span><small>%s</small><b>%s</b>%s</span></div>' % (c, ic(i), k, v, x) for c, i, k, v, x in [
        ("blue", "layers", "Current Rate", "$68.00/hr", ""), ("orange", "coins", "Proposed Rate", "$72.00/hr", ""), ("green", "bars", "Variation", "+$4.00/hr", ""),
        ("blue", "pie", "Increase", "5.88%", ""), ("purple", "calc", "Est. Monthly Impact", "+$400.00", "<small>(illustrative, based on 100 hrs)</small>")])
    items = [["Domestic Assistance", "SERV-DA001", pill(ic("user") + " Daily Living", "blue"), "Hour", "$68.00", "$72.00", "02 Oct 2026", pill("Pending Approval", "yellow"), ic("more-v")]]
    var = card("Variation Request", kv([("Request ID", "VR-000912"), ("Requested By", "ABC Care Services"), ("Requested On", "28 Nov 2026, 10:20am"),
                                        ("Reason", "Wage and cost pressure adjustment"), ("Notes", "Review requested increase from $68.00/hr to $72.00/hr for Domestic Assistance."),
                                        ("Approval Path", "Care Manager -&gt; Commercial Manager -&gt; Finance")], k="100px", cls="lines"), icon="file", hcls="plain", cls="sub")
    imp = card("Commercial Impact", '<dl class="kv tot2">%s</dl>' % "".join("<dt>%s</dt><dd>%s</dd>" % (k, v) for k, v in [
        ("Current Rate", "$68.00"), ("Proposed Rate", "$72.00"), ("Estimated Hours", "100"), ("Cost Difference", "+$400.00"), ("% Increase", "+5.88%")]),
        icon="bars", acts=pill(ic("info") + " Illustrative impact analysis only (not a client estimate).", "blue"), hcls="plain", cls="sub")
    detail = card(None, '<div class="row">%s<div><div class="row"><b class="eh-n">Commercial Agreement: AG-000256</b>%s</div><small>Domestic Assistance - Rate Review</small></div>'
                  '<span class="sp"></span>%s%s</div>' % ('<span class="th2-ic">%s</span>' % ic("file"), pill("Pending Approval", "yellow"),
                                                          btn("Open in Module 2", M2_CA, icon="ext", size="sm"), menu_btn("More", [("download", "Export", None)], size="sm")) +
                  '<div class="emeta">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in [
                      ("user", "Supplier", "ABC Care Services<br>(SUP-000128)"), ("sitemap", "Agreement Type", "Service Provider<br>Agreement"),
                      ("calendar", "Effective Date", "02 Oct 2026"), ("calendar", "Review Date", "31 Dec 2026"),
                      ("layers", "Status", pill("Active with Pending Variation", "green"))]) + tiles +
                  '<b class="ink" style="display:block;margin:10px 0 4px">%s Agreement Details</b>' % ic("layers") +
                  table(["Service", "Code", "Category", "Unit", "Current Rate", "Proposed Rate", "Effective From", "Approval Status", ""], items, "v2t compact") +
                  '<div class="mt"></div>' + g("1fr 1fr", var, imp) + '<div class="mt"></div>' +
                  callout("Agreement Notes", '<ul><li>Supplier-only enquiry: handled through Commercial Agreement, not Estimates.</li><li>Proposed rate is pending approval and not yet effective.</li>'
                          '<li>No client has been linked to this commercial review.</li><li>Once approved, update Module 2 Commercial Agreements.</li></ul>'))
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Commercial Agreement (1)", "Fees & Invoices (0)", "Documents (3)",
            "Internal Notes (1)", "History"]
    return es_record("Commercial Agreement", "Commercial Agreement", tabs, g("280px minmax(0,1fr)", lst, detail), ES_DESC_B, variant="b")


def side_summary(title, rows, icon="bars"):
    return card(title, '<dl class="kv tot2 sm">%s</dl>' % "".join("<dt>%s</dt><dd>%s</dd>" % (k, v) for k, v in rows), icon=icon, hcls="plain", cls="sub")


def quick_list(items):
    return card("Quick Actions", stack(*[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in items]), icon="bolt", hcls="plain", cls="sub")


def es_fees():
    data = [("FEE-000042", ("Fee", "purple"), "Supplier on-boarding fee<br>(one-off)", "28 Nov 2026", pill(ic("check") + " Approved", "green", cls="lg"), "$500.00", "Module 12 – AR"),
            ("INV-001784", ("Invoice", "blue"), "Domestic Assistance<br>services – Oct 2026<br>(100 hrs @ $68.00/hr)", "31 Oct 2026", pill(ic("check") + " Approved", "green", cls="lg"), "$6,800.00", "Module 12 – AP"),
            ("INV-001862", ("Invoice", "blue"), "Domestic Assistance<br>services – Nov 2026<br>(30 hrs @ $68.00/hr)", "28 Nov 2026", pill(ic("arrow-r") + " In Progress", "blue", cls="lg"), "$2,040.00", "Module 12 – AP")]
    rows = [['<span class="row">%s<a class="lnk b u" href="#">%s</a></span>' % (ic("file"), n), pill(t, c, cls="round"), d, dt, st, am, pill(m, "purple", cls="round"),
             '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more"))] for n, (t, c), d, dt, st, am, m in data]
    left = tab_head("dollar", "Fees &amp; Invoices (3)", "View commercial fees, supplier invoice links and finance records related to this enquiry.",
                    menu_btn("Add Fee / Invoice", [("plus", "Add Fee", None), ("plus", "Add Supplier Invoice", None)], icon="plus") + menu_btn("More", [("download", "Export", None)])) + \
        mini_stats([("layers", "blue", "3", "Total Items"), ("file", "purple", "1", "Fees<br>(Referral / One-off)"), ("refresh", "green", "2", "Supplier Invoices<br>(Bills)"),
                    ("card", "orange", "0", "Credit Notes"), ("coins", "orange", "$9,350.00", "Total Amount")]) + \
        table(["Document No.", "Type", "Description", "Date", "Status", "Amount", "Source Module", "Actions"], rows, "v2t") + '<div class="mt"></div>' + \
        callout("Finance Notes", '<ul><li>FEE-000042: Supplier on-boarding fee approved and recorded.</li><li>INV-001784: October services invoice approved and scheduled for payment.</li>'
                '<li>INV-001862: November services invoice received, pending final review.</li></ul>')
    right = stack(side_summary("Enquiry Finance Summary", [("Enquiry No:", "ENQ-000478"), ("Total Fees:", "$500.00"), ("Total Supplier Invoices:", "$8,840.00"),
                                                           ("Credit Notes:", "$0.00"), ("Total Amount:", "$9,350.00"),
                                                           ("Related Commercial Agreement:", a("AG-000256 " + ic("ext"), ES["11"], "lnk b")),
                                                           ("Commercial Agreement Status:", pill("Active with Pending Variation", "green"))]),
                  quick_list([("ext", "Open Commercial Agreement", ES["11"]), ("plus", "Add Supplier Invoice", None), ("plus", "Add Fee", None),
                              ("plus", "Add Credit Note", None), ("file", "View Finance Record", None)]))
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Commercial Agreement (1)", "Fees & Invoices (3)", "Documents (3)",
            "Internal Notes (1)", "History"]
    return es_record("Fees & Invoices", "Fees & Invoices", tabs, g("minmax(0,1fr) 250px", left, right), ES_DESC_B, variant="c").replace("Sarch Chen", "Sarah Chen")


DOC_TYPES = {"Supplier Correspondence": ("mail", "purple"), "Proposal / Quote": ("tag", "blue"), "Commercial Agreement": ("file", "green"),
             "Supporting Document": ("folder", "yellow"), "Other": ("file", "gray")}


def es_documents():
    data = [("DOC-001245", "Proposed Rate Increase<br>(68 to 72 per hour).pdf", "Supplier Correspondence", "Rate Review", "v1.0", "28 Nov 2026,<br>10:20am", "Sarah Chen", "pdf"),
            ("DOC-001246", "Service Rate Breakdown<br>and Justification.pdf", "Proposal / Quote", "Pricing", "v1.0", "28 Nov 2026,<br>10:25am", "Sarah Chen", "pdf"),
            ("DOC-001247", "Commercial Agreement<br>(Current).docx", "Commercial Agreement", "Agreement", "v2.0", "15 Mar 2025,<br>9:15am", "James Wu", "doc"),
            ("DOC-001248", "Domestic Assistance –<br>Service Catalogue.pdf", "Supporting Document", "Service Details", "v1.0", "28 Nov 2026,<br>10:30am", "Sarah Chen", "pdf"),
            ("DOC-001249", "ABC Care – Insurance<br>Certificate (Current).pdf", "Supplier Correspondence", "Compliance", "v1.0", "10 Jul 2026,<br>2:05pm", "James Wu", "pdf"),
            ("DOC-001250", "Internal Review Notes –<br>Rate Change.docx", "Other", "Internal", "v1.0", "28 Nov 2026,<br>11:00am", "Sarah Chen", "doc")]
    rows = [['<span class="row">%s<a class="lnk b u" href="#">%s</a></span>' % (ic("file-pdf", "red") if k == "pdf" else ic("file", "blue2"), n), dn,
             pill(ic(DOC_TYPES[t][0]) + " " + t, DOC_TYPES[t][1], cls="lg"), c, v, d, who, '<div class="row">%s%s</div>' % (btn("View", None, icon_r="ext", size="sm"), ic("more-v"))]
            for n, dn, t, c, v, d, who, k in data]
    left = tab_head("folder", "Documents (6)", "View and manage all documents related to this enquiry.",
                    btn("Upload Document", None, icon="plus", size="sm") + btn("Create from Template", None, icon="file", size="sm") + menu_btn("More", [("download", "Download", None)], size="sm")) + \
        mini_stats([("file", "blue", "6", "Total Documents"), ("check", "green", "1", "Commercial Agreement"), ("arrow-r", "purple", "2", "Supplier Correspondence"),
                    ("file", "blue", "1", "Proposal / Quote"), ("folder", "orange", "1", "Supporting Document"), ("box", "gray", "1", "Other")]).replace('class="mstats"', 'class="mstats sm7"') + \
        '<div class="row mt">%s<a class="ibtn" href="#">%s</a>%s%s%s%s</div>' % (inp("", "Search documents...", icon="search", w="180px"), ic("filter"),
                                                                              sel_("Document Type: All"), sel_("Category: All"), sel_("Uploaded By: All"), sel_("Date: All")) + \
        table(["Document No.", "Document Name", "Type", "Category", "Version", "Uploaded On", "Uploaded By", "Actions"], rows, "v2t compact")
    summ = card("Document Summary", '<dl class="kv tot2 sm"><dt>Total Documents</dt><dd><b>6</b></dd></dl><b class="small ink">By Type</b>' +
                "".join('<div class="dsum">%s<span>%s</span><b>%s</b></div>' % (ic(DOC_TYPES[t][0], DOC_TYPES[t][1]), t, n) for t, n in [
                    ("Commercial Agreement", 1), ("Supplier Correspondence", 2), ("Proposal / Quote", 1), ("Supporting Document", 1), ("Other", 1)]),
                icon="bars", hcls="plain", cls="sub")
    right = stack(summ, quick_list([("upload", "Upload Document", None), ("file", "Create from Template", None), ("link", "Link to Commercial Agreement", ES["11"]),
                                    ("download", "Download Selected", None)]))
    content = g("minmax(0,1fr) 220px", left, right) + '<div class="mt"></div>' + \
        callout("Document Notes", '<ul><li>ABC Care Services requested a rate increase for Domestic Assistance from $68.00/hour to $72.00/hour (+5.88%).</li>'
                '<li>Proposal, justification and current agreement are saved for review.</li><li>Pending commercial approval before updating the agreement.</li></ul>')
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Commercial Agreement (1)", "Fees & Invoices (3)", "Documents (6)",
            "Internal Notes (1)", "History"]
    return es_record("Documents", "Documents", tabs, content)


def es_notes():
    notes = [("Rate increase request received", "ABC Care Services requested a rate increase for Domestic Assistance<br>from $68.00/hr to $72.00/hr (+5.88%) effective from next review period.",
              [("mail", "Update", "blue"), ("calendar", "Commercial", "purple")], ("SC", "Sarah Chen"), "28 Nov 2026, 10:20am"),
             ("Cost impact analysis", "Estimated impact (100 hrs):<br>- Current cost: $6,800.00 (100 x $68.00)<br>- Proposed cost: $7,200.00 (100 x $72.00)<br>- Increase: $400.00 (+5.88%). Within acceptable range.",
              [("bars", "Analysis", "blue"), ("coins", "Commercial", "purple")], ("JW", "James Wu"), "28 Nov 2026, 11:05am"),
             ("Decision – proceed with variation", "Recommend to proceed with Commercial Agreement variation<br>(AG-000256). Prepare draft variation for management approval.",
              [("check", "Decision", "green"), ("calendar", "Commercial", "purple")], ("SC", "Sarah Chen"), "28 Nov 2026, 2:17pm"),
             ("Action – draft and approval", "Next steps:<br>1. Draft variation for AG-000256.<br>2. Obtain internal approval (Ops + Finance).<br>3. Send variation to ABC Care Services for sign-off.",
              [("calendar", "Action", "orange"), ("calendar", "Commercial", "purple")], ("SC", "Sarah Chen"), "28 Nov 2026, 2:20pm"),
             ("Follow-up with supplier", "Follow up with ABC Care Services by 02 Dec 2026 for their response<br>to the draft variation.",
              [("chat", "Follow Up", "green"), ("calendar", "Commercial", "purple")], ("SC", "Sarah Chen"), "28 Nov 2026, 2:22pm")]
    rows = [['<div class="row top">%s<div><b>%s</b><small class="dark">%s</small></div></div>' % (ic("file"), t, b),
             '<div class="stack tags">%s</div>' % "".join(pill(ic(i) + " " + x, c) for i, x, c in tags),
             '<span class="row">%s %s</span>' % (av(ini, "sm slate"), who), d,
             '<div class="row"><a class="ibtn" href="#">%s</a><a class="ibtn" href="#">%s</a></div>' % (ic("pencil"), ic("trash"))] for t, b, tags, (ini, who), d in notes]
    content = tab_head("clipboard", "Internal Notes (5)", "Private notes for the care team only. Not visible to the supplier.",
                       sel_("All Notes", w="180px") + btn("Add Internal Note", None, icon="plus")) + \
        note_composer("Add an internal note (e.g. update, action, discussion, reminder)...", ["Update", "Action", "Analysis", "Decision", "Follow Up", "Commercial", "Other"]).replace(
            'pill round">Analysis', 'pill blue round">Analysis').replace('pill gray round">Decision', 'pill green round">Decision') + \
        table(["Note", "Tags", "Created By", "Date &amp; Time", "Actions"], rows, "v2t compact") + '<div class="mt"></div>' + \
        callout("Note", '<ul><li>Internal notes are for ATS Pro Care staff only and will not be shared with the supplier.</li>'
                '<li>Use tags to categorise notes (e.g. Update, Action, Analysis, Decision, Follow Up, Commercial).</li></ul>')
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Commercial Agreement (1)", "Fees & Invoices (3)", "Documents (6)",
            "Internal Notes (5)", "History"]
    return es_record("Internal Notes", "Internal Notes", tabs, content, ES_DESC_B, variant="d")


EV = {"Follow-up": ("chat", "green"), "Action": ("bolt", "orange"), "Decision": ("check", "green"), "Analysis": ("bars", "purple"), "Interaction": ("chat", "blue"),
      "Document": ("file", "purple"), "Link": ("link", "blue"), "Status": ("refresh", "blue"), "Enquiry Details": ("file", "purple"), REASON: ("tag", "pink"),
      "Verification": ("shield", "green")}


def es_history():
    ev = [("28 Nov 2026, 2:22pm", "Follow-up", "Internal note added: follow up with supplier by<br>02 Dec 2026", "SC", "Internal Notes", "-", "Note added"),
          ("28 Nov 2026, 2:20pm", "Action", "Internal action created for draft and approval", "SC", "Internal Notes", "-", "Action note added"),
          ("28 Nov 2026, 2:17pm", "Decision", "Commercial variation recommended to proceed", "SC", "Internal Notes", "Pending review", "Proceed with variation"),
          ("28 Nov 2026, 11:05am", "Analysis", "Cost impact analysis note added", "JW", "Internal Notes", "-", "Analysis note added"),
          ("28 Nov 2026, 10:45am", "Interaction", "Phone call logged: rate review discussion", "SC", "Interactions", "-", "Call logged"),
          ("28 Nov 2026, 10:20am", "Interaction", "Email logged: proposal sent to supplier", "SC", "Interactions", "-", "Email logged"),
          ("28 Nov 2026, 10:18am", "Document", "Uploaded Proposed Rate Variation.pdf", "SC", "Documents", "5 docs", "6 docs"),
          ("28 Nov 2026, 10:16am", "Link", "Linked Commercial Agreement AG-000256", "SYS", "Commercial<br>Agreement", "0 linked", "1 linked"),
          ("28 Nov 2026, 10:14am", "Status", "Enquiry created and assigned", "SYS", "Overview", "Draft", "Assigned"),
          ("28 Nov 2026, 10:13am", "Enquiry Details", "Service details captured", "SC", "Overview", "Incomplete", "Completed"),
          ("28 Nov 2026, 10:12am", REASON, "Selected Service Provision / Delivery and<br>Pricing / Rates", "SC", "Overview", "None", "2 reasons selected"),
          ("28 Nov 2026, 10:11am", "Verification", "Supplier contact and authority verified", "SC", "Verification", "Unverified", "Verified")]
    who = {"SC": (av("SC", "sm slate"), "Sarah Chen"), "JW": (av("JW", "sm slate"), "James Wu"), "SYS": ('<span class="av sm slate">%s</span>' % ic("settings"), "System")}
    rows = [[d, pill(ic(EV[t][0]) + " " + t, EV[t][1], cls="lg"), de, '<span class="row">%s %s</span>' % who[u], ar, pv, nv, btn("View", None, size="xs")]
            for d, t, de, u, ar, pv, nv in ev]
    left = tab_head("history", "History (12)", "Complete audit trail of changes and activity for this enquiry.",
                    sel_("All Events", w="150px") + sel_("Last 30 days", icon="calendar", w="140px") + btn("Export History", None, icon="download", size="sm")) + \
        mini_stats([("calendar", "blue", "12", "Total Events"), ("refresh", "green", "2", "Status Changes"), ("user", "purple", "7", "User Actions"),
                    ("file", "orange", "2", "Document Updates"), ("clock", "blue", "28 Nov 2026, 2:22pm", "Last Updated")]).replace(
            '<b>28 Nov 2026, 2:22pm</b><small>Last Updated</small>', '<small>Last Updated</small><b class="sm">28 Nov 2026, 2:22pm</b>') + \
        table(["Date &amp; Time", "Event Type", "Description", "User / Source", "Related Area", "Previous Value", "New Value", "Actions"], rows, "v2t compact xs")
    right = stack(side_summary("History Summary", [(ic("calendar") + " Created On:", "28 Nov 2026, 10:14am"), (ic("user") + " Created By:", "Sarah Chen"),
                                                   (ic("clock") + " Last Updated:", "28 Nov 2026, 2:22pm"), (ic("bolt") + " Latest Event:", "Follow-up note added"),
                                                   (ic("lock") + " Audit Mode:", pill("Read-only", "blue"))], "file"),
                  quick_list([("filter", "Filter History", None), ("download", "Export History", None), ("link", "View Linked Record", ES["11"]),
                              ("ext", "Open Commercial Agreement", ES["11"])]))
    content = g("minmax(0,1fr) 210px", left, right) + '<div class="mt"></div>' + \
        callout("Audit Note", '<ul><li>All enquiry changes are recorded automatically for audit purposes.</li><li>History is read-only and cannot be edited directly.</li>'
                '<li>Linked record actions are traceable across interactions, documents and commercial agreement updates.</li></ul>')
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (3)", "Commercial Agreement (1)", "Fees & Invoices (3)", "Documents (6)",
            "Internal Notes (5)", "History (12)"]
    return es_record("History", "History", tabs, content, "View and manage enquiry details, interactions, commercial agreement, documents and history.", variant="d")


# ---------------------------------------------------------------------------
# New client — Emily Wilson, ENQ-001246 (step 1 is the Clients > New Client search)
# ---------------------------------------------------------------------------
NCL = {k: ENC + "%s.html" % k for k in ["1", "2", "3", "4", "5", "7", "7.1", "7.2", "7.3", "7.4", "8", "8.1", "9", "10", "11", "12", "13", "14", "15"]}
NCL["edit"] = ENC + "Edit New Client Details Modal.html"
NCL_STEPS = [NCL["1"], NCL["2"], NCL["3"], NCL["4"], NCL["5"]]
EW_STRIP = dict(initials="EW", av="lg blue", name="Emily Wilson", badge="Prospective Client", badge_color="purple",
                meta=[("phone", "0412 555 210"), ("mail", "emily.wilson@email.com"), ("pin", "Parramatta NSW 2150")],
                right='<div class="norec">%s<div><b>No existing record found</b><small>This will be created as a new client.</small></div></div>' % ic("info"))
EW_KEY = [("Record Type:", None, "New Client Enquiry"), ("Prospect:", None, "Emily Wilson"), ("Source:", None, "Phone"),
          ("Record Status:", None, pill("No existing record", "blue", cls="round"))]
EW_KEY2 = [("Record Type:", None, "New Client Enquiry"), ("Prospect:", None, "Emily Wilson"), ("Source:", None, "Phone"),
           ("%ss:" % REASON, None, pill("3 selected", "blue", cls="round")), ("Status:", None, "New")]
EW_SEL = card("Selected %ss" % REASON, '<div class="selt">%s</div>' % "".join(
    '<div class="selt-r %s">%s<b>%s</b>%s</div>' % (c, ic(i), t, ic("x")) for i, t, c in [
        ("calendar", "Booking / Appointment", "blue"), ("coins", "Funding / Budget", "purple"), ("megaphone", "General Enquiry", "orange")]),
    icon="calendar", hcls="plain", cls="side")
NCL_SUB = "This is a new client enquiry after no existing match was found in the system."


def ncl_search():
    return enquiry_search("client", False)


def icon_fld(icon, label, control, req=False):
    return '<div class="ifld">%s%s</div>' % (ic(icon), fld(label, control, req=req))


def ncl_verify():
    a_ = card("Contact Details (Enquirer)", stack(
        icon_fld("user", "Contact Name", inp("Emily Wilson"), True), icon_fld("phone", "Phone", inp("0412 555 210"), True),
        icon_fld("mail", "Email", inp("emily.wilson@email.com"), True), icon_fld("phone", "Preferred Contact Method", sel_("Phone"), True),
        icon_fld("calendar", "Best Contact Time", sel_("Afternoon (1:00pm - 5:00pm)"))), icon="user", hcls="plain", cls="sub")
    b_ = card("Identity Verification", stack(
        icon_fld("id", "Verification Method", sel_("Photo ID + DOB"), True), icon_fld("calendar", "Date of Birth", inp("18 Aug 1988", icon_r="calendar"), True),
        icon_fld("id", "ID Type", sel_("Driver Licence"), True),
        icon_fld("clip", "Evidence / File", '<div class="fchip">%s<div><b>Driver_Licence_Emily_Wilson.pdf</b><small>PDF • 1.4 MB</small></div>%s</div>' % (ic("file", "blue2"), ic("x")), True),
        btn("Verify", None, "primary").replace('class="btn', 'class="btn block'),
        callout("Identity verified", "Verified at 28 Nov 2026, 2:18pm", "ok", "check-circle")), icon="id", hcls="plain", cls="sub")
    c_ = card("Authority to Enquire", stack(
        icon_fld("user", "Authority Type", sel_("Self / Prospective Client"), True), icon_fld("users", "Relationship", sel_("Self"), True),
        icon_fld("file", "Authority Evidence", inp("Not required", ro=True)),
        callout("", "<b>Authority confirmed</b> - Emily is enquiring on her own behalf.", "ok", "check-circle")), icon="shield", hcls="plain", cls="sub")
    summary = '<div class="card vsum2"><div class="row">%s<b>Verification<br>Summary</b></div>%s</div>' % (
        '<span class="ib sq lg">%s</span>' % ic("clipboard"),
        "".join('<div class="vs2">%s<span>%s<br>%s</span></div>' % (ic(i, "green" if i == "check-circle" else ""), t, v) for i, t, v in [
            ("check-circle", "Identity", "Verified"), ("check-circle", "Contact Details", "Confirmed"), ("user", "Relationship", "Self"),
            ("check-circle", "Authority", "Confirmed"), ("clip", "Evidence", "Provided")]))
    main = rec_strip(EW_STRIP) + '<div class="sh3"><h2>Verify Contact / Authority</h2><p>Confirm the enquirer\'s identity, contact details, and authority to enquire on behalf of themselves or another person.</p></div>' + \
        g("1fr 1fr 1fr", a_, b_, c_) + summary + foot(btn("Back to Search", NCL["1"], size="lg"), btn("Next: %s" % REASON, NCL["3"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 2, NCL_STEPS), key_info(EW_KEY),
            guidance("Verification Guidance", ["Confirm the enquirer's contact details (name, phone, email, preferred contact time).",
                                               "Verify the enquirer's identity using a valid form of ID and date of birth (e.g. Driver Licence, Passport or Medicare).",
                                               "Confirm the enquirer is authorised to enquire (e.g. the person themselves, or an authorised representative)."]),
            workflow()]
    return wizard_page("New Enquiry — Verify Contact / Authority", EC_CRUMBS, NCL_SUB, 2, main, side, NCL_STEPS)


def ncl_reason():
    tiles = [REASON_TILES[i] for i in (0, 1, 2, 3, 4, 5, 6, 9)]
    rows = [("calendar", "blue", "Booking /<br>Appointment", fld("Enquiry Sub-Type", sel_("Initial Assessment / Consultation"), req=True),
             fld("Preferred Date / Range", '<div class="inp">%s From 03 Dec 2026 &nbsp;–&nbsp; <span class="blue">To</span> 10 Dec 2026</div>' % ic("calendar")),
             fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True)),
            ("coins", "purple", "Funding /<br>Budget", fld("Enquiry Sub-Type", sel_("Funding &amp; Budget Enquiry"), req=True),
             fld("Topic", sel_("Service eligibility / budget guidance")), fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True)),
            ("megaphone", "orange", "General<br>Enquiry", fld("Enquiry Sub-Type", sel_("General Service Enquiry"), req=True),
             fld("Topic", sel_("Available services and support")), fld("Priority", sel_('<span class="sdot orange"></span>Medium'), req=True))]
    sel_rows = "".join('<div class="selrow"><div class="sr-name %s">%s<b>%s</b></div>%s%s%s<a class="sr-del" href="#">%s</a></div>' % (
        c, ic(i), t, f1, f2, f3, ic("trash")) for i, c, t, f1, f2, f3 in rows)
    selected = card("Selected %ss <small>(3)</small>" % REASON, sel_rows +
                    '<div class="row top mt">%s<div style="flex:1"><b class="small ink">Enquiry Summary</b> <span class="muted small">(optional)</span>%s</div></div>' % (
                        ic("chat"), ta("Emily would like to book an initial assessment, discuss funding guidance, and make a general enquiry about available services.", count="143 / 1000")),
                    icon="list", sub="Provide key details for each selected enquiry reason.", hcls="plain", cls="sub")
    main = rec_strip(EW_STRIP) + card(None, section_head("layers", "Step 3: %s" % REASON,
                                                          "Select one or more main reasons for this enquiry. The enquiry can include multiple reasons (e.g. booking and funding).") +
                                       '<p class="small b ink" style="margin:6px 0">A. Select %s(s) (multiple selection)</p>' % REASON +
                                       reason_tiles({0, 1, 7}, tiles).replace('class="rtiles"', 'class="rtiles four"') + '<div class="mt"></div>' + selected) + \
        foot(btn("Back: Verify Contact / Authority", NCL["2"], size="lg", icon="arrow-l"), btn("Next: Enquiry Details", NCL["4"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 3, NCL_STEPS), key_info(EW_KEY), EW_SEL, workflow(long=True)]
    return wizard_page("New Enquiry — %s" % REASON, EC_CRUMBS, NCL_SUB, 3, main, side, NCL_STEPS)


SERVICES = [("user", "purple", "Independence", "Domestic Assistance", "Medium", "orange", "House cleaning, 2 hrs/week"),
            ("plus", "green", "Clinical", "Allied Health (OT)", "Medium", "orange", "Home safety & equipment advice"),
            ("utensils", "orange", "Daily Living", "Meal Preparation", "Low", "", "Discuss options and availability")]


def ncl_details():
    info = card("A. Enquiry Information", form([
        fld("Enquiry No. (Auto)", inp("ENQ-000789", ro=True)), fld("Enquiry Date", inp("25 Nov 2026", icon="calendar"), req=True),
        fld("Source", sel_("Phone"), req=True), fld("Referred By", sel_("Self"))], "1fr 1fr 1fr 1fr") +
        '<div class="mt-s"><b class="small">Client Interest Program(s) <span class="req">*</span></b><div class="row" style="gap:26px">%s</div></div>' % "".join(
            cbx(t, c) for t, c in [("Support at Home (SAH)", True), ("Residential Aged Care", False), ("NDIS", False), ("Other", False)]),
        hcls="plain", cls="sub")
    det = card("B. Enquiry Details", form([fld("Enquiry Subject", inp("Booking service appointment & funding advice"), req=True),
                                          fld("Requested Start Date", inp("03 Dec 2026", icon="calendar"))], "2fr 1fr") +
               fld("Enquiry Description", ta("Emily would like to book an initial home visit / assessment and get advice on her funding eligibility and available services under Support at Home. She is also seeking general information about service options, costs and next steps.", count="215 / 1,000"), req=True),
               hcls="plain", cls="sub")
    rows = [[cbx("", True), pill(ic(i) + " " + cat, c, cls="lg"), sel_(svc), sel_("SAH"), sel_('<span class="sdot %s"></span>%s' % (dc, pr)), inp(n),
             '<span class="row blue">%s%s</span>' % (ic("pencil"), ic("trash"))] for i, c, cat, svc, pr, dc, n in SERVICES]
    svcs = card("C. Requested Services <small>(preliminary interest)</small> %s" % ic("info"),
                table(["%s" % cbx("", True), "Service Category", "Service (Initial Interest)", "Program", "Priority", "Notes", "Actions"], rows, "v2t compact"),
                acts=btn("Add Service", None, icon="plus", size="xs"), hcls="plain", cls="sub")
    notes = card("D. Internal Notes <small>(optional)</small>", ta("First enquiry from Emily. Keen to proceed with assessment. Please schedule with Care Team and provide funding guidance at the visit.", count="132 / 1,000"),
                 icon="chat", hcls="plain", cls="sub")
    att = card("E. Attachments <small>(optional)</small>", g("1fr 1fr", '<div class="fchip">%s<b>Referral Info (from GP).pdf</b><small>(245 KB)</small>%s</div>' % (ic("file", "purple"), ic("x")),
                                                             '<div class="upload">%s Drag &amp; drop files here or <a class="lnk u" href="#">Browse</a></div>' % ic("upload")),
               icon="clip", hcls="plain", cls="sub")
    main = rec_strip(EW_STRIP) + card(None, section_head("clipboard", "Step 4: Enquiry Details",
                                                          "Capture the key details of the enquiry, services required, timing and any supporting information.") +
                                       stack(info, det, svcs, notes, att)) + \
        foot(btn("Back: %s" % REASON, NCL["3"], size="lg", icon="arrow-l"), btn("Next: Review &amp; Create", NCL["5"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 4, NCL_STEPS), key_info(EW_KEY2), EW_SEL, workflow(long=True)]
    return wizard_page("New Enquiry — Enquiry Details", EC_CRUMBS, NCL_SUB, 4, main, side, NCL_STEPS)


def ncl_review():
    strip = dict(EW_STRIP, right=EW_STRIP["right"].replace("This will be created as a new client.", "A new client enquiry will be created."))
    rows = [[pill(ic(i) + " " + cat, c, cls="lg"), svc, "SAH", '<span class="sdot %s"></span>%s' % (dc, pr), esc(n)] for i, c, cat, svc, pr, dc, n in SERVICES]
    body = (rv2("file", "Enquiry Information", form([fld("Enquiry No. (Auto)", inp("ENQ-000789", ro=True)), fld("Enquiry Date", inp("25 Nov 2026", icon="calendar")),
                                                     fld("Source", inp("Phone", icon="phone")), fld("Referred By", inp("Self", icon="user")),
                                                     fld("Status (Initial)", pill("New", "purple", cls="lg block2"))], "1fr 1fr 1fr 1fr 0.8fr")) +
            rv2("layers", "Client Interest Program(s)", cbx("Support at Home (SAH)", True)) +
            rv2("chat", "3. Enquiry Subject &amp; Description", '<dl class="kv boxed">%s</dl>' % (
                "<dt>Enquiry Subject</dt><dd>Booking service appointment &amp; funding advice</dd><dt>Enquiry Description</dt>"
                "<dd><div class=\"ta ro\">Emily would like to book an initial home visit / assessment and get advice on her funding eligibility and available services under Support at Home. She is also seeking general information about service options, costs and next steps.</div></dd>")) +
            rv2("list", "4. Requested Services (Preliminary Interest)", table(["Service Category", "Service (Initial Interest)", "Program", "Priority", "Notes"], rows, "v2t compact")) +
            rv2("clipboard", "5. Internal Notes", '<div class="ta ro">First enquiry from Emily. Keen to proceed with assessment. Please schedule with Care Team and provide funding guidance at the visit.</div>') +
            rv2("clip", "6. Attachments", '<div class="fchip" style="max-width:280px">%s<b>Referral Info (from GP).pdf</b><small>(245 KB)</small></div>' % ic("file", "purple")))
    main = rec_strip(strip) + card(None, section_head("clipboard", "Step 5: Review &amp; Create", "Review the enquiry information below. If correct, create the enquiry record.") + body) + \
        foot(btn("Back: Enquiry Details", NCL["4"], size="lg", icon="arrow-l"),
             '<div class="row">%s%s</div>' % (btn("Edit", NCL["4"], size="lg", icon="pencil"), btn("Create Enquiry", NCL["7"], "primary", size="lg", icon="check")))
    side = [vprogress("Enquiry Progress", WIZ, 5, NCL_STEPS), key_info(EW_KEY2[:3] + [("%ss:" % REASON, None, pill("3 Selected", "blue", cls="round")), ("Status:", None, "New")]),
            EW_SEL, workflow(long=True)]
    return wizard_page("New Enquiry — Review &amp; Create", EC_CRUMBS, NCL_SUB, 5, main, side, NCL_STEPS)


def rv2(icon, title, body):
    return '<div class="rv2"><div class="rv2-h">%s<b>%s</b></div><div class="rv2-b">%s</div></div>' % (ic(icon), title, body)


# ---------------------------------------------------------------------------
# Enquiry record, second style ("Enquiry Record – ENQ-…", Back to Enquiries, Convert to …) — New client and New Supplier
# ---------------------------------------------------------------------------
TAB_ICONS.update({"Linked Clients & Contacts": "users", "History & Audit": "history", "Linked Records": "link", "Workers": "users",
                  "Commercial Agreements": "handshake", "Contacts": "user"})


def rec_b(title, h1, sub, strip, tabs, active, targets, content, convert_label, convert_target, overlay="", crumb="Enquiry Record"):
    acts = btn("Back to Enquiries", HOME, icon="chev-l") + btn("Edit", None, icon="pencil") + \
        btn(convert_label, convert_target, "green", icon="user-plus") + menu_btn("Actions", [("history", "History & Audit", None), ("file", "Upload Document", None)])
    head = '<div class="ph"><div class="ph-ic">%s</div><div><h1>%s</h1><p class="ink">%s</p></div><div class="actions">%s</div></div>' % (ic("clipboard"), h1, sub, acts)
    body = crumbs([("Enquiries", HOME), (crumb, None)]) + head + strip + btabs(tabs, active, targets).replace('class="btabs"', 'class="btabs sm"') + content + overlay
    return app2(title, body)


def wf_vertical(states):
    """states: (label, state) — done | cur | todo"""
    return '<ul class="wfv">%s</ul>' % "".join('<li class="%s"><i></i><span>%s</span>%s</li>' % (st, lab, ic("check-circle") if st == "cur" else "")
                                              for lab, st in states)


NCL_TARGETS = {"Overview": NCL["7"], "Linked Clients & Contacts": NCL["8"], "Linked Clients": NCL["8"], "Interactions": NCL["9"], "Linked Enquiries": NCL["10"],
               "Appointments": NCL["11"], "Estimates": NCL["12"], "Fees & Invoices": None, "Documents": NCL["13"], "Internal Notes": NCL["14"],
               "History & Audit": NCL["15"], "History": NCL["15"]}
NCL_TABS = ["Overview", "Linked Clients & Contacts (1)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)",
            "Fees & Invoices (0)", "Documents (1)", "Internal Notes (1)", "History & Audit"]
EW_STRIP_REC = dict(EW_STRIP, right='<div class="qual">%s<div><b>Qualification Status: Qualified</b><small>Ready to convert to a client</small></div></div>' % ic("check-circle"))
EW_SUB = "Emily Wilson &nbsp;•&nbsp; New Client Enquiry &nbsp;•&nbsp; Created 25 Nov 2026"
EW_REC_KEY = key_info([("Record Type:", None, "New Client Enquiry"), ("Prospect:", None, "Emily Wilson"), ("Program(s):", None, "Support at Home (SAH)"),
                       ("%ss:" % REASON, None, "Booking / Appointment, Funding / Budget, General Enquiry"), ("Assigned To:", None, "Sarah Chen (Care Manager)"),
                       ("Next Action:", None, "Convert to client /<br>Set up onboarding")])
NCL_WF = card("Enquiry Workflow", wf_vertical([("New", "todo"), ("Assigned", "todo"), ("In Progress", "todo"), ("Waiting", "todo"), ("Qualified", "cur"),
                                                ("Converted", "todo"), ("Closed", "todo")]), icon="sitemap", hcls="plain", cls="sub")


def ncl_record(title, active, content, overlay="", tabs=None):
    return rec_b("Enquiry Record ENQ-001246 — " + title, "Enquiry Record – ENQ-001246", EW_SUB, rec_strip(EW_STRIP_REC).replace("card rstrip", "card rstrip white"),
                 tabs or NCL_TABS, active, NCL_TARGETS, content, "Convert to Client", NCL["7.1"], overlay)


def ncl_overview_content():
    summary = card("Enquiry Summary", g("1fr 1.2fr", kv([("Enquiry No.", "ENQ-001246"), ("Enquiry Date", ic("calendar") + " 25 Nov 2026"), ("Source", ic("phone") + " Phone"),
                                                          ("Referred By", ic("user") + " Self"), ("Status", pill("Qualified", "green", cls="wide"))], k="100px", cls="icons"),
                                        '<div class="small"><b class="ink">Enquiry Subject</b><p style="margin:2px 0 8px">Booking service appointment &amp; funding advice</p>'
                                        '<b class="ink">Interest Program(s)</b><p class="row" style="margin:2px 0 8px">%s Support at Home (SAH)</p><b class="ink">%ss</b>'
                                        '<div class="row mt-s">%s%s%s</div></div>' % (ic("home"), REASON, pill(ic("calendar") + " Booking /<br>Appointment", "blue", cls="lg"),
                                                                                      pill(ic("coins") + " Funding<br>Budget", "pink", cls="lg"), pill(ic("megaphone") + " General<br>Enquiry", "orange", cls="lg"))),
                   icon="clipboard", hcls="plain", cls="sub")
    quick = card("Quick Actions", stack(btn("Convert to Client", NCL["7.1"], "green", icon="user-plus", size="sm").replace('class="btn', 'class="btn block'),
                                        *[btn(t, tg, icon=i, size="sm").replace('class="btn', 'class="btn block') for i, t, tg in [
                                            ("user-plus", "Assign to Team", None), ("calendar", "Schedule Appointment", NCL["11"]), ("calc", "Create Estimate", ENN + "1.html"),
                                            ("chat", "Add Interaction", NCL["9"]), ("file", "Add Internal Note", NCL["14"]), ("upload", "Upload Document", NCL["13"])]]),
                 icon="bolt", hcls="plain", cls="sub")
    verif = card("Contact &amp; Authority Verification", '<div class="vrow">%s</div>' % "".join(
        '<div>%s%s<span><b>%s</b><small>%s</small></span></div>' % (ic(i), ic("check-circle", "green"), t, s) for i, t, s in [
            ("id", "Identity Verified", "Match: Yes (Driver Licence)"), ("phone", "Contact Verified", "Phone &amp; Email Confirmed"),
            ("users", "Authority to Enquire", "Self (Prospective Client)")]), icon="shield", hcls="plain", cls="sub")
    steps = card("Next Steps", "".join('<div class="ns">%s<span>%s</span></div>' % ('<input type="checkbox">', t) for t in [
        "Confirm client intention to proceed", "Review and finalise estimate", "Prepare client onboarding (profile &amp; consents)", "Convert to client and create Client ID",
        "Set up service agreement (if required)"]), icon="flag", hcls="plain", cls="sub")
    recent = card("Recent Interactions (2)", '<div class="ri">%s<div><b>Phone Call</b><p>Initial enquiry from Emily. Discussed home visit, funding options under SAH and next steps.</p></div><small>25 Nov 2026, 10:20 AM</small></div>'
                  '<div class="ri">%s<div><b>Email – Information Sent</b><p>Sent SAH information pack, service options and next step to book an assessment.</p></div><small>25 Nov 2026, 10:45 AM</small></div>' % (
                      '<span class="ib soft green">%s</span>' % ic("phone"), '<span class="ib soft">%s</span>' % ic("mail")),
                  icon="chat", acts=a("View All →", NCL["9"], "lnk small b"), hcls="plain", cls="sub")
    appt = card("Upcoming Appointment (1)", '<div class="row"><b class="ink">%s Initial Assessment (Home Visit)</b><span class="sp"></span>%s</div><div class="kd mt-s">%s 03 Dec 2026 &nbsp; %s 10:00 AM – 11:00 AM<br>%s Parramatta NSW 2150<br>%s Care Assessor – James Lee</div>' % (
        ic("calendar"), pill("Scheduled", "green"), ic("calendar"), ic("clock"), ic("pin"), ic("user")), icon="calendar", acts=a("View All →", NCL["11"], "lnk small b"), hcls="plain", cls="sub")
    related = card("Related Records", '<div class="relrow">%s</div>' % "".join('<a href="%s">%s<span><b>%s</b><small>%s</small></span>%s</a>' % (L(tg), ic(i), t, s, ic("chev-r")) for i, t, s, tg in [
        ("users", "Linked Clients &amp; Contacts (1)", "Michael Wilson (Spouse)", NCL["8"]), ("calc", "Estimates (1)", "EST-000567 – Draft", NCL["12"]),
        ("calendar", "Appointments (1)", "03 Dec 2026 – Scheduled", NCL["11"]), ("file", "Documents (1)", "Referral Info (from GP).pdf", NCL["13"]),
        ("pencil", "Internal Notes (1)", "Assessment to be arranged", NCL["14"])]), icon="link", hcls="plain", cls="sub")
    left = g("1.8fr 1fr", summary, quick) + '<div class="mt-s"></div>' + verif + '<div class="mt-s"></div>' + g("1fr 1.1fr 1.1fr", steps, recent, appt) + '<div class="mt-s"></div>' + related
    return g("minmax(0,1fr) 250px", left, stack(NCL_WF, EW_REC_KEY))


def ncl_overview():
    return ncl_record("Overview", "Overview", ncl_overview_content())


EW_KEY_SIDE = [("Record Type:", None, "New Client Enquiry"), ("Prospect:", None, "Emily Wilson"), ("Program(s):", None, "Support at Home (SAH)"),
               ("%ss:" % REASON, None, "Booking / Appointment, Funding / Budget, General Enquiry"), ("Assigned To:", None, "-")]


def ncl_linked_clients_content():
    empty = '<div class="empty3">%s<b>No linked clients yet</b><p>Link an existing client, family member or related record if relevant to this enquiry.</p><div class="row" style="justify-content:center;gap:18px">%s<a class="lnk" href="#">%s Search possible matches</a></div></div>' % (
        ic("users"), btn("Link Existing Client", None, "primary", icon="plus", size="sm"), ic("search"))
    sugg = card("Possible Match Suggestions", table(["Client ID", "Client Name", "Relationship (Suggestion)", "Status", "Program", "Action"], [
        ['<span class="row">%s<a class="lnk" href="#">CL-001892</a></span>' % ic("user"), "Margaret Wilson", "Mother", pill("Active", "green"), "Home Care Package",
         btn("Review Match", None, icon="eye", size="xs")],
        ['<span class="row">%s<a class="lnk" href="#">CL-002145</a></span>' % ic("user"), "Daniel Wilson", "Emergency Contact / Family", pill("Inactive", "gray"), "-",
         btn("Review Match", None, icon="eye", size="xs")]], "v2t compact"),
        icon="search", sub="Potential existing client records that may be related to this enquiry. These are suggestions only and are not linked records.", hcls="plain", cls="sub")
    guide = callout("Linking Guidance", '<ul><li>Link related clients only where there is a clear relationship or consent.</li>'
                    '<li>Prospective enquiries can be linked to existing family or representative records before conversion.</li>'
                    '<li>Linked clients do not convert this prospect into an active client.</li><li>Maintain privacy and authority checks before linking records.</li></ul>')
    left = card(None, tab_head("users", "Linked Clients (0)", "Related clients, family members or existing records linked to this enquiry.",
                               btn("Link Existing Client", NCL["8.1"], icon="link", size="sm") + btn("Create Related Record", NCL["8.1"], icon="plus", size="sm")) +
                mini_stats([("users", "blue", "0", "Total Linked Clients"), ("sitemap", "blue", "0", "Family Relationships"), ("user", "blue", "0", "Representatives"),
                            ("search", "blue", "0", "Existing Client Matches")]) +
                '<div class="card mt-s"><div class="ihead six"><span>Client ID</span><span>Client Name</span><span>Relationship</span><span>Status</span><span>Program</span><span>Linked By</span><span>Actions</span></div>%s</div>' % empty +
                '<div class="mt-s"></div>' + sugg + '<div class="mt-s"></div>' + guide)
    right = stack(quick_list([("link", "Link Existing Client", NCL["8.1"]), ("calc", "Create Estimate", ENN + "1.html"),
                              ("chat", "Add Interaction", NCL["9"]), ("upload", "Upload Document", NCL["13"])]),
                  key_info(EW_KEY_SIDE + [("Next Action:", None, "Review possible matches")], "Linked Client Guidance"))
    return g("minmax(0,1fr) 250px", left, right)


def ncl_linked_clients():
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
            "Documents (1)", "Internal Notes (1)", "History"]
    strip = rec_strip(dict(EW_STRIP, right="")).replace("card rstrip", "card rstrip white")
    return rec_b("Enquiry Record ENQ-001246 — Linked Clients", "Enquiry Record – ENQ-001246", EW_SUB, strip, tabs, "Linked Clients", NCL_TARGETS,
                 ncl_linked_clients_content(), "Convert to Client", NCL["7.1"]).replace(btn("Convert to Client", NCL["7.1"], "green", icon="user-plus"), "")


def seg2(options, on):
    return '<span class="seg2">%s</span>' % "".join('<span class="%s">%s</span>' % ("on" if o == on else "", o) for o in options)


def ncl_related_record():
    chips = "".join(pill(ic(i) + " " + t, "blue", cls="lg") for i, t in [("users", "Family Member"), ("heart", "Spouse"), ("phone", "Emergency Contact")])
    form_ = (ov_head("user-plus", "Create Related Record", "Create a related client or contact profile and link them to the primary client enquiry.", NCL["8"]) +
             '<div class="ovb">' +
             callout("A guardian or family member does not necessarily receive care services and does not automatically gain legal authority.",
                     "Their relationship, authority and permissions are recorded separately and verified as required.") +
             '<div class="card rstrip white">%s<div class="rs-main"><b class="rs-name">Michael Wilson</b><div class="small">Related Person (to Emily Wilson)</div></div><div class="row">%s</div></div>' % (av("MW", "lg blue"), chips) +
             card("Relationship to Primary Client", '<div class="g" style="--cols:2fr 210px">%s%s</div>' % (form([
                 fld("Relationship Type", sel_("Family Member"), req=True), fld("Relationship Detail", sel_("Spouse"), req=True),
                 fld("Relationship Roles", sel_(pill("Family Member ×", "blue") + " " + pill("Emergency Contact ×", "blue")), req=True),
                 fld("Linked To", sel_("Emily Wilson", icon="user"), req=True), fld("Primary Client Status %s" % ic("info"), sel_("Prospective Client"), span=2)], "1fr 1fr 1.4fr"),
                 callout("", "Being a family member does not automatically grant authority to view, access, or make decisions on behalf of the client.")),
                 icon="users", hcls="plain", cls="sub") +
             g("1.2fr 1fr",
               card("Client / Contact Profile", form([fld("Title", sel_("Mr")), fld("First Name", inp("Michael"), req=True), fld("Middle Name", inp("")), fld("Last Name", inp("Wilson"), req=True),
                                                      fld("Preferred Name", inp("Michael")), fld("Date of Birth", inp("20 Apr 1946", icon="calendar")), fld("Gender", sel_("Male"), span=2)],
                                                     "0.7fr 1fr 1fr 1fr") + '<div class="row mt-s">%s%s</div>' % (pill(ic("users") + " Contact Only " + ic("info"), "blue", cls="lg"),
                                                                                                             pill(ic("x-circle") + " Not a Service Recipient " + ic("info"), "blue", cls="lg")),
                    icon="user", hcls="plain", cls="sub"),
               card("Contact Details", form([fld("Mobile", inp("0412 888 765")), fld("Other Phone", inp("")), fld("Email", inp("michael.wilson@email.com"), span=2),
                                            fld("Preferred Contact Method", sel_("Mobile"), req=True), fld("Best Contact Time", sel_("Morning (8:00am – 12:00pm)"))], "1fr 1fr"),
                    icon="phone", hcls="plain", cls="sub")) +
             g("1fr 1fr",
               card("Address", form([fld("Address Line 1", inp("12 Willow Street"), req=True), fld("Address Line 2", inp("")), fld("Suburb", inp("Parramatta"), req=True),
                                     fld("State", sel_("NSW"), req=True), fld("Postcode", inp("2150"), req=True)], "1fr 0.8fr 0.7fr"),
                    icon="pin", acts=cbx("Same address as Emily Wilson"), hcls="plain", cls="sub"),
               card("Demographics &amp; Preferences", form([fld("Language", sel_("English"), req=True), fld("Cultural Background", sel_("Australian")),
                                                            fld("Interpreter Required", seg2(["Yes", "No"], "No")), fld("Communication Preference", sel_("Phone", icon="chat"), span=2)], "1fr 1fr 0.8fr"),
                    icon="users", hcls="plain", cls="sub")) +
             card("Authority &amp; Permissions", '<div class="g" style="--cols:1fr 1.3fr 1.2fr">%s%s%s</div>' % (
                 callout("Authority is separate from relationship.", "A person may be a family member but still requires specific authority and permissions to discuss, access or make decisions on behalf of the client."),
                 stack(fld("Authority Verification Status", sel_("Pending Verification"), req=True),
                       fld("Authority Evidence", '<div class="row">%s%s</div>' % ('<div class="fchip">%s<b>Authority_Document.pdf</b><small>(228 KB)</small>%s</div>' % (ic("clip"), ic("x")),
                                                                                btn("Upload Evidence", None, icon="upload", size="sm")))),
                 '<div class="stack" style="--g:4px">%s</div>' % "".join("<div>%s</div>" % cbx(t, c) for t, c in [
                     ("Authorised to discuss care arrangements", True), ("Authorised to discuss funding and financial matters", True),
                     ("Authorised to make relevant decisions", False), ("Consent to share information obtained", False)])), icon="shield", hcls="plain", cls="sub") +
             card("Additional Details", '<div class="g" style="--cols:200px 1fr">%s%s</div>' % (
                 fld("Emergency Contact", seg2(["Yes", "No"], "Yes"), req=True),
                 fld("Notes", ta("Spouse of Emily Wilson. Main contact for general enquiries and appointment coordination.", count="72 / 500"))), icon="file", hcls="plain", cls="sub") +
             '</div><div class="ovf">%s%s</div>' % (btn("Cancel", NCL["8"], size="lg"), btn("Save &amp; Link", NCL["8"], "primary", size="lg")))
    bg = ew_record_a("Linked Clients &amp; Contacts", "Linked Clients & Contacts",
                     '<div class="empty3 tall">%s<b>No linked Clients or Contacts</b><p>There are no related people linked to this enquiry yet.</p>%s%s</div>' % (
                         ic("users"), btn("Create Related Record", None, "primary", icon="plus", size="sm"), btn("Link Existing Record", None, icon="link", size="sm")),
                     tabs=["Overview", "Linked Clients & Contacts (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (0)", "Documents (0)", "Notes", "History"],
                     overlay=overlay(form_, "modal", "min(1000px, 70vw)"))
    return bg


EW_TARGETS_A = dict(NCL_TARGETS, Notes=NCL["14"])


EW_BAR_11 = [("clipboard", "Enquiry No.:", "ENQ-001246"), ("chat", "Enquiry Title:", "Initial care enquiry - booking, funding and general enquiry"),
             ("calendar", "Created On:", "25 Nov 2026, 4:15pm"), ("user", "Created By:", "Sarah Chen"), ("flag", "Priority:", pill("Medium", "yellow"))]
EW_BAR_12 = [("clipboard", "Enquiry No.", "ENQ-001246"), (None, "Enquiry Title", "Booking service appointment &amp; funding advice"),
             ("calendar", "Created On", "25 Nov 2026, 10:20am"), ("user", "Created By", "Sarah Chen"), (None, "Priority", '<span class="sdot orange"></span>Medium')]
EW_RIGHT_12 = '<div class="rs-rcol"><div class="row">%s <a class="blue" href="#">%s</a></div><div>%s</div></div>' % (
    pill("Program: <b>Support at Home (SAH)</b>", "purple", "home"), ic("ext"), '<span class="sdot" style="background:#7c3aed"></span>Status: <b>New</b>')


def ew_record_a(title, active, content, tabs, overlay="", desc="View and manage enquiry details, interactions, appointments, estimates, documents and history.",
                strip_right=None, bar_items=None, badge_extra=""):
    st = dict(EW_STRIP, right=strip_right if strip_right is not None else EW_RIGHT_12)
    if badge_extra:
        st["badge"] = st["badge"] + "</span> " + badge_extra + "<span>"
    strip = rec_strip(st).replace("card rstrip", "card rstrip white")
    acts = btn("Edit", None, icon="pencil") + btn("Add Interaction", NCL["9"], icon="chat") + btn("Schedule Appointment", NCL["11"], icon="calendar") + \
        menu_btn("More", [("history", "History", NCL["15"])])
    bar = enq_bar(bar_items or EW_BAR_12)
    return record_page("Enquiry Record ENQ-001246 — " + title, "Enquiry Record: ENQ-001246", desc, strip, bar, tabs, active, EW_TARGETS_A, content, acts, "", overlay)


# ---------------------------------------------------------------------------
# Convert modals (client and supplier share the chrome)
# ---------------------------------------------------------------------------
def conv_chrome(title, sub, who, badge, steps, cur, progress, purpose, readiness, body, footer, close, done_all=False, icon="user-plus", ticks=False):
    """steps: (title, sub, target); cur 1-based; steps before cur show a green tick. who=None hides the record box,
    progress=None hides the progress bar, ticks=True puts the tick in place of the number (supplier style)."""
    st = []
    for i, (t, s, tg) in enumerate(steps, 1):
        cls = "on" if i == cur else ""
        tick = ic("check-circle", "green") if (i < cur or (done_all and i < len(steps))) else ""
        if ticks:
            done = i < cur or (done_all and i < len(steps))
            inner = '<i class="%s">%s</i><span><b>%s</b></span>' % ("ok" if done else "", ic("check") if done else str(i), t)
        else:
            inner = '<i>%d</i><span><b>%s</b><small>%s</small></span>%s' % (i, t, s, tick)
        st.append('<a class="cst %s" href="%s">%s</a>' % (cls, L(tg), inner))
        if i < len(steps):
            st.append(ic("chev-r", "cst-ar"))
    box = '<div class="cbox">%s<span class="sp"></span>%s</div>' % (who, pill(badge, "purple", cls="lg")) if who else '<span class="sp"></span>'
    head = ('<div class="ovh">%s<div><h2>%s</h2><p>%s</p></div>%s<a class="x" href="%s">%s</a></div>') % (
        '<span class="th2-ic %s">%s</span>' % ("green" if icon != "user-plus" else "", ic(icon)), title, sub, box, L(close), ic("x"))
    bar = '<div class="cprog">%s<b>Conversion Progress:</b> %s<span class="sep">|</span><b>Purpose:</b> %s<span class="sp"></span>%s</div>' % (
        ic("info"), progress, purpose, pill(readiness, "yellow", cls="lg") if readiness else "") if progress is not None else ""
    return head + '<div class="cst-row %s">%s</div>' % ("ticks" if ticks else "", "".join(st)) + bar + '<div class="ovb">%s</div>' % body + '<div class="ovf">%s</div>' % footer


def carried(rows, title="Information to be Carried Forward", sub="The following records and information will be linked to the new client profile."):
    return card(title, '<div class="cf">%s</div>' % "".join(
        '<div>%s<b>%s</b><span>%s</span>%s</div>' % (ic(i), k, v, ic("check-circle", "green")) for i, k, v in rows), icon="layers", sub=sub, hcls="plain", cls="sub")


CLIENT_CARRY = [("user", "Client Profile Information", "Personal, contact, address, demographics"), ("users", "Linked Clients &amp; Contacts", "1 related contact (Michael Wilson – Spouse)"),
                ("chat", "Interactions", "2 interactions (phone, email)"), ("link", "Linked Enquiries", "0 linked enquiries"), ("calendar", "Appointments", "1 appointment (03 Dec 2026)"),
                ("calc", "Estimates", "1 estimate (EST-000567 – Draft)"), ("file", "Documents", "1 document (GP Referral.pdf)"), ("pencil", "Internal Notes", "1 internal note"),
                ("history", "History &amp; Audit", "Complete enquiry history will be retained")]
CLIENT_STEPS = [("Client Setup", "Configure the new client profile", NCL["7.1"]), ("Review &amp; Verify", "Check conversion requirements and data", NCL["7.2"]),
                ("Confirm &amp; Convert", "Final review, declarations and consent", NCL["7.3"]), ("Completed", "Client created and ready for onboarding", NCL["7.4"])]
EW_WHO = "<div><small>Enquiry: <b>ENQ-001246</b></small><br><b>Emily Wilson</b></div>"


def ncl_convert(step):
    sub = "Convert this enquiry to a client profile and move to Client Management (Module 2)."
    if step == 1:
        left = stack(card("Client Details (Client Setup)", form([fld("Client Name", inp("Emily Wilson", ro=True)), fld("Client ID (New)", inp("", "Auto-generate (e.g. CL-000789)", icon_r="info", ro=True)),
                                                                  fld("Primary Program", sel_("Support at Home (SAH)"), req=True), fld("Client Status (After Conversion)", sel_("Onboarding Pending"), req=True),
                                                                  fld("Assigned Team", sel_("Care Services"), req=True), fld("Assigned Care Manager", sel_("Sarah Chen"), req=True)], "1fr 1fr"),
                          icon="user", sub="Configure the new client profile based on the enquiry information.", hcls="plain", cls="sub"),
                     card("Program &amp; Service Setup (Initial)", '<div class="g" style="--cols:1fr 1fr 1fr">%s</div>' % "".join(
                         '<div><b class="small">%s %s</b><div class="mt-s">%s</div></div>' % (t, ic("info") if i else "", cbx(c, on)) for t, c, on, i in [
                             ("Service Agreement", "Create a Client Service Agreement (draft) after conversion", True, True), ("Initial Services", "Set up initial service(s)", False, True),
                             ("Onboarding Tasks", "Create onboarding task list", True, False)]),
                          icon="settings", sub="Define the initial setup for the client (can be updated during onboarding).", hcls="plain", cls="sub"),
                     card("Additional Client Profile Settings", '<div class="g" style="--cols:1fr 1fr 1fr">%s%s%s</div>' % (
                         stack(fld("Client Type", sel_("Client (Service Recipient)")), fld("Client Category <span class=\"opt\">(optional)</span>", sel_("Older Person"))),
                         stack(fld("Profile Visibility %s" % ic("info"), sel_("Standard (Care Team)")), fld("Referral Source", sel_("Self"))),
                         fld("Initial Notes <span class=\"opt\">(optional)</span>", ta("Proceed to client onboarding after conversion.", count="46 / 500"))),
                          icon="filter", hcls="plain", cls="sub"))
        right = stack(carried(CLIENT_CARRY), callout("Next Step", 'After setting up the client profile, click "Next: Review &amp; Verify" to check that all conversion requirements are met before proceeding.'))
        body = g("1.15fr 1fr", left, right)
        footer = btn("Cancel", NCL["7"], size="lg") + btn("Next: Review &amp; Verify", NCL["7.2"], "primary", size="lg", icon_r="chev-r")
        prog, purpose, ready = "Step 1 of 4 – Client Setup", "Set up the client profile, assign the program and care team, and configure initial service and onboarding settings.", "Overall Readiness: 5 of 7 Complete"
    elif step == 2:
        reqs = [("user", "Personal and contact details", ("Completed", "green"), "View"), ("id", "Identity verification (ID and contact)", ("Verified", "green"), "View"),
                ("users", "Authority &amp; consent (primary and related)", ("Pending Verification", "orange"), "Verify / Upload"),
                ("stetho", "Initial consultation / needs assessment", ("Completed", "green"), "View"), ("clipboard", "Client intention to proceed (service / funding)", ("Confirmed", "green"), "View"),
                ("layers", "Program &amp; funding eligibility", ("Assessed", "green"), "View"), ("file", "Duplicate client check", ("No Duplicate Found", "green"), "View")]
        rows = [['<span class="row">%s%s</span>' % (ic(i), t), pill(ic("check-circle" if c == "green" else "clock") + " " + s, c, cls="lg"),
                 btn(a_, None, size="xs", icon="upload" if a_ != "View" else None)] for i, t, (s, c), a_ in reqs]
        left = stack(card("Conversion Readiness Checklist", table(["Requirement", "Status", "Action"], rows, "v2t compact"), icon="list-check",
                          sub="Check that key conversion requirements are met and take action on any outstanding items.", hcls="plain", cls="sub"),
                     card("Verification Summary", mini_stats([("check", "green", "5 Completed", "Requirements met"), ("clock", "orange", "1 Pending", "Action required"),
                                                              ("info", "blue", "1 Optional", "Can continue with onboarding")]), icon="shield", hcls="plain", cls="sub"))
        right = stack(carried(CLIENT_CARRY), callout("Next Step", 'Once all mandatory requirements are completed or appropriately managed, click "Next: Confirm &amp; Convert" to review the final summary, declarations and convert the enquiry to a client.'))
        body = g("1fr 1fr", left, right)
        footer = btn("Back: Client Setup", NCL["7.1"], size="lg", icon="chev-l") + btn("Next: Confirm &amp; Convert", NCL["7.3"], "primary", size="lg", icon_r="chev-r")
        prog, purpose, ready = "Step 2 of 4 – Review &amp; Verify", "Validate client information, verification, consent and readiness before conversion.", "Overall Readiness: 5 of 7 Complete"
    elif step == 3:
        a_ = '<div class="rvs blue"><div class="rvs-h">%s<b>A. Client Profile (New)</b></div><div class="rvs-b">%s</div></div>' % (ic("user"), kv([
            ("Client Name", "Emily Wilson"), ("Client ID", "<i>Automatically generated upon conversion</i>"), ("Client Status (After Conversion)", pill("Onboarding Pending", "purple")),
            ("Primary Program", "Support at Home (SAH)"), ("Assigned Team", "Care Services"), ("Assigned Care Manager", "Sarah Chen")], k="200px", cls="lines"))
        b_ = '<div class="rvs blue"><div class="rvs-h">%s<b>B. Conversion Readiness</b><span class="sp"></span>%s</div></div>' % (ic("shield"), pill(ic("check-circle") + " All Mandatory Requirements Met", "green", cls="lg"))
        c_ = '<div class="rvs blue"><div class="rvs-h">%s<b>C. Information to be Carried Forward</b></div><div class="rvs-b"><div class="cf two">%s</div></div></div>' % (ic("layers"), "".join(
            '<div>%s<b>%s</b><span>%s</span>%s</div>' % (ic(i), k, v.replace(" will be retained", " retained"), ic("check-circle", "green")) for i, k, v in CLIENT_CARRY))
        d_ = '<div class="rvs blue"><div class="rvs-h">%s<b>D. Post-Conversion Actions</b></div><div class="rvs-b row wrap" style="gap:24px">%s</div></div>' % (ic("flag"), "".join(
            cbx(t, True) for t in ["Create client profile", "Retain enquiry history", "Set status to Onboarding Pending", "Move to Client Management (Module 2)"]))
        left = card("Final Conversion Summary", a_ + b_ + c_ + d_, icon="list-check", sub="Please review the client profile, conversion readiness and information to be carried forward.", hcls="plain", cls="sub")
        right = card("Declarations", '<div class="stack">%s%s</div>' % (
            cbx("I confirm that the prospective client (Emily Wilson) has agreed to proceed with onboarding."),
            cbx("I have reviewed the client details, authority, consent and program/funding requirements, and confirm they are appropriate for conversion.")) +
            '<div class="mt"></div>' + callout("Important Information", '<ul><li>Conversion will create a client profile in Client Management (Module 2).</li>'
                                               '<li>It does not automatically approve funding, activate services, accept estimates or create financial transactions.</li>'
                                               '<li>Pending items (e.g. related contact authority or funding assessment) can be completed during onboarding.</li></ul>'),
            icon="clipboard", sub="Please confirm the following before converting this enquiry to a client.", hcls="plain", cls="sub")
        body = g("1.35fr 1fr", left, right)
        footer = btn("Back: Review &amp; Verify", NCL["7.2"], size="lg", icon="chev-l") + btn("Confirm &amp; Convert", NCL["7.4"], "green", size="lg", icon="user-plus")
        prog, purpose, ready = "Step 3 of 4 – Confirm &amp; Convert", "Review the final details, confirm declarations and create the client profile.", ""
    else:
        okb = '<div class="okbanner">%s<div><h2>Conversion Successful</h2><p>Emily Wilson has been converted to a client and is ready for onboarding.</p></div></div>' % '<span class="ib green lg">%s</span>' % ic("check")
        outc = card("Conversion Outcome", '<div class="cf">%s</div>' % "".join('<div><b>%s</b><span>%s</span>%s</div>' % (k, v, ic("check-circle", "green")) for k, v in [
            ("Enquiry", "ENQ-001246 – " + pill("Converted", "green")), ("Client profile", "Created"), ("Client ID", "CL-000789"), ("Client status", pill("Onboarding Pending", "purple")),
            ("Primary program", "Support at Home (SAH)"), ("Assigned team", "Care Services"), ("Assigned care manager", "Sarah Chen"), ("Client Management", "Record created in Module 2")]),
            icon="user", hcls="plain", cls="sub")
        carry = carried([("user", "Personal &amp; Contact Profile", "All captured details")] + CLIENT_CARRY[1:-1] + [("history", "History &amp; Audit", "Full enquiry history retained, including conversion event")],
                        "Information Carried Forward", "The following records and information from the enquiry have been retained and linked to the client.")
        nxt = callout("What happens next?", '<ul><li>Continue client onboarding in Client Management (Module 2).</li><li>Confirm funding arrangements and budget (if applicable).</li>'
                      '<li>Prepare and execute the Client Service Agreement.</li><li>Set up and commence authorised services.</li></ul>')
        body = okb + g("1fr 1.1fr", outc, carry) + '<div class="mt"></div>' + g("1fr 1fr", nxt, '<div class="row" style="justify-content:flex-end;align-self:end;gap:10px">%s%s</div>' % (
            btn("Back to Enquiry", NCL["7"], size="lg", icon="chev-l"), btn("View Client Profile", CB_OVERVIEW, "green", size="lg", icon="user-plus")))
        footer = ""
        prog, purpose, ready = "Step 4 of 4 – Completed", "Enquiry successfully converted to a client and moved to Client Management (Module 2).", ""
    inner = conv_chrome("Convert to Client", sub, EW_WHO, "Prospective Client", CLIENT_STEPS, step, prog, purpose, ready, body, footer, NCL["7"], done_all=(step == 4))
    if step == 4:
        inner = inner.replace('<div class="ovf"></div>', "")
    return ncl_record("Convert to Client — step %d" % step, "Overview", ncl_overview_content(), overlay(inner, "modal", "min(1180px, 82vw)"))


def irows(rows):
    """rows: (icon, color, type, subject, when, direction_pill, outcome_pill, notes, reasons)"""
    out = []
    for i, c, t, s, w, d, o, notes, reasons in rows:
        out.append('<div class="irow"><div class="irow-top"><span class="row">%s<b>%s</b></span><span>%s</span><span class="row">%s%s</span>%s<span class="row">%sSarah Chen</span>%s%s</div>'
                   '<div class="irow-sum"><div class="row top">%s<div><b>Summary Notes</b><p>%s</p></div></div><div class="row top">%s<div><b>Related %ss</b><div class="row wrap">%s</div></div></div></div></div>' % (
                       '<span class="ib soft %s">%s</span>' % (c, ic(i)), t, s, ic("calendar"), w, d, ic("user"), o, ic("more-v"), ic("file"), notes, ic("tag"), REASON,
                       "".join(pill(r, "blue") for r in reasons)))
    return '<div class="card ilist"><div class="ihead"><span>Type</span><span>Subject</span><span>Date/Time</span><span>Direction</span><span>Logged By</span><span>Outcome</span><span>Actions</span></div>%s</div>' % "".join(out)


def ncl_b(title, active, content, tabs):
    strip = rec_strip(dict(EW_STRIP, right="")).replace("card rstrip", "card rstrip white")
    return rec_b("Enquiry Record ENQ-001246 — " + title, "Enquiry Record – ENQ-001246", EW_SUB, strip, tabs, active, NCL_TARGETS, content,
                 "Convert to Client", NCL["7.1"]).replace(btn("Convert to Client", NCL["7.1"], "green", icon="user-plus"), "")


NCL_TABS_B = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
              "Documents (1)", "Internal Notes (1)", "History"]


def ncl_interactions():
    rows = irows([("phone", "green", "Phone Call", "Initial enquiry call", "25 Nov 2026,<br>3:25pm", pill(ic("arrow-d") + " Inbound", "purple"), pill("Follow-up required", "orange", cls="lg"),
                   "Emily enquired about support at home, asked about possible appointment availability, indicative funding options and general service information.",
                   ["Booking / Appointment", "Funding / Budget", "General Enquiry"]),
                  ("mail", "purple", "Email", "Follow-up information<br>sent", "25 Nov 2026,<br>4:20pm", pill(ic("arrow-r") + " Outbound", "purple"), pill("Information sent", "green", cls="lg"),
                   "Follow-up email sent to Emily with introductory service information, indicative next steps, and a request for preferred appointment times.",
                   ["General Enquiry", "Booking / Appointment"])])
    empty = '<div class="empty2">%s<b>Add another interaction</b><p>Add a call, email, note or other communication to build a complete record of this enquiry.</p>%s</div>' % (
        ic("chat"), btn("Add Interaction", None, icon="plus", size="sm"))
    summary = card("Interaction Summary", '<div class="isum">%s</div>' % "".join('<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i), k, v) for i, k, v in [
        ("calendar", "Last Contact", "25 Nov 2026, 4:20pm"), ("phone", "Preferred Contact Method", "Phone (0412 555 210)"), ("calendar", "Next Follow-up Due", "27 Nov 2026")]),
        icon="bars", hcls="plain", cls="sub")
    left = mini_stats([("chat", "blue", "2", "Total Interactions"), ("phone", "green", "1", "Calls"), ("mail", "purple", "1", "Emails"), ("file", "purple", "0", "Notes"),
                       ("calendar", "blue", "25 Nov 2026, 4:20pm", "Last Contact")]).replace('<b>25 Nov 2026, 4:20pm</b><small>Last Contact</small>',
                                                                                          '<small>Last Contact</small><b class="sm">25 Nov 2026, 4:20pm</b>') + \
        '<div class="mt"></div>' + rows + '<div class="mt"></div>' + empty
    content = card(None, tab_head("chat", "Interactions (2)", "Track calls, emails, notes and follow-up communication for this enquiry.",
                                  btn("Add Interaction", None, icon="plus", size="sm") + btn("Send Email", None, icon="mail", size="sm") +
                                  btn("Log Phone Call", None, icon="phone", size="sm") + btn("Create Follow-up Task", None, icon="list-check", size="sm")) +
                   g("minmax(0,1fr) 240px", left, stack(summary, quick_list([("plus", "Add Interaction", None), ("mail", "Send Email", None), ("phone", "Log Phone Call", None),
                                                                              ("list-check", "Create Follow-up Task", None)]))) + '<div class="mt"></div>' +
                   callout("Notes (Interactions)", '<ul><li>All communication related to this enquiry should be recorded here, including calls, emails, notes and follow-up actions.</li>'
                           '<li>Each interaction can relate to one or more enquiry reasons (e.g. Booking / Appointment, Funding / Budget, General Enquiry).</li></ul>'))
    return ncl_b("Interactions", "Interactions", content, NCL_TABS_B)


def ncl_linked_enquiries():
    empty = '<div class="card empty3 tall2">%s<b>No linked enquiries yet</b><p>Emily Wilson has no other enquiries linked to this record.</p><div class="row" style="justify-content:center;gap:12px">%s%s%s</div></div>' % (
        ic("link"), btn("Link Existing Enquiry", None, "primary", icon="plus"), btn("Create New Enquiry", NEWENQ, icon="file"), btn("Search Enquiries", None, icon="search"))
    left = card(None, tab_head("link", "Linked Enquiries (0)", "Other enquiries related to this prospective client (e.g. previous website, event or referral enquiries).") +
                mini_stats([("link", "blue", "0", "Total Linked Enquiries"), ("check", "green", "0", "Qualified"), ("refresh", "blue", "0", "In Progress"),
                            ("hourglass", "orange", "0", "Waiting")]) + '<div class="mt"></div>' + empty + '<div class="mt-s"></div>' +
                callout("", "<b>Note:</b> Multiple enquiry reasons (e.g. Booking, Funding, General Enquiry) are part of this enquiry (ENQ-001246) and do not create separate enquiries."))
    wf = card("Enquiry Workflow", '<ul class="wfv cur-blue"><li class="cur"><i></i><span>New</span><span class="pill gray">Current</span></li>%s</ul>' % "".join(
        '<li><i></i><span>%s</span></li>' % t for t in ["Assigned", "In Progress", "Waiting", "Qualified", "Converted", "Closed"]), icon="sitemap", hcls="plain", cls="sub")
    right = stack(wf, key_info(EW_KEY_SIDE + [("Next Action:", None, "Assign to team /<br>Schedule appointment")]))
    return ncl_b("Linked Enquiries", "Linked Enquiries", g("minmax(0,1fr) 250px", left, right), NCL_TABS_B)


NCL_TABS_A = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
              "Documents (1)", "Internal Notes (1)", "History"]


def ncl_appointments():
    row = ('<div class="card ilist"><div class="ihead seven"><span>Appointment Type</span><span>Date / Time</span><span>Mode</span><span>Assigned To</span><span>Status</span><span>Actions</span></div>'
           '<div class="irow"><div class="irow-top seven"><span class="row top">%s<span><b>Initial Consultation</b><small class="dark">Prospective client discussion and service needs review</small></span></span>'
           '<span>%s 04 Dec 2026, 10:30am<br>%s 60 mins</span><span class="row">%sPhone</span><span class="row">%sSarah Chen</span>%s<span class="row">%s%s</span></div>'
           '<div class="irow-sum three"><div class="row top">%s<div><b>Summary Notes:</b><p>Discuss care needs, possible Support at Home options, approximate funding pathway and next steps.</p></div></div>'
           '<div class="row top">%s<div><b>Related %ss:</b><div class="row wrap">%s%s%s</div></div></div><div class="row top">%s<div><b>Confirmation:</b><p>Confirmation sent by SMS and email</p></div></div></div></div></div>') % (
        ic("chev-d"), ic("calendar"), ic("clock"), ic("phone"), ic("user"), pill(status_dot("Scheduled"), "green", cls="lg"), btn("View", None, icon="eye", size="xs"), ic("more-v"),
        ic("file"), ic("tag"), REASON, pill("Booking / Appointment", "purple"), pill("Funding / Budget", "green"), pill("General Enquiry", "yellow"), ic("mail"))
    empty = '<div class="empty2">%s<b>No completed or cancelled appointments yet</b><p>There are no completed or cancelled appointments for this enquiry at this time.</p></div>' % ic("calendar")
    left = tab_head("calendar", "Appointments (1)", "Schedule and track appointments related to this enquiry.",
                    btn("Schedule Appointment", None, "primary", icon="plus", size="sm") + btn("Send Confirmation", None, icon="mail", size="sm") + menu_btn("More", [("download", "Export", None)], size="sm")) + \
        mini_stats([("calendar", "blue", "1", "Total Appointments"), ("check", "green", "1", "Scheduled"), ("check", "blue", "0", "Completed"), ("x", "red", "0", "Cancelled"),
                    ("calendar", "purple", "04 Dec 2026, 10:30am", "Next Appointment")]).replace('<b>04 Dec 2026, 10:30am</b><small>Next Appointment</small>',
                                                                                              '<small>Next Appointment</small><b class="sm">04 Dec 2026, 10:30am</b>') + \
        '<div class="mt"></div>' + row + '<div class="mt"></div>' + empty
    right = stack(side_summary("Appointment Summary", [("Next Appointment:", "04 Dec 2026, 10:30am"), ("Mode:", "Phone"), ("Assigned To:", "Sarah Chen"), ("Duration:", "60 mins"),
                                                       ("Confirmation Status:", pill(ic("check-circle") + " Sent", "green")), ("Follow-up:", "Prepare preliminary estimate")], "calendar"),
                  quick_list([("plus", "Schedule Appointment", None), ("calendar", "Reschedule", None), ("mail", "Send Confirmation", None), ("x-circle", "Cancel Appointment", None)]))
    content = g("minmax(0,1fr) 230px", left, right) + '<div class="mt"></div>' + callout("Notes (Appointments)", '<ul><li>Appointment records should include scheduling details (date, time and duration), the communication method (e.g. phone, in-person or video), attendee details (e.g. client, family member, staff), the outcome of the appointment (e.g. information provided, decisions, next steps) and any follow-up actions (e.g. estimates, service arrangements, additional meetings).</li>'
                                                                                         '<li>Keeping complete and clear appointment records helps ensure continuity of care, accurate follow-up and a consistent client experience.</li></ul>')
    return ew_record_a("Appointments", "Appointments", content, NCL_TABS_A, strip_right="", bar_items=EW_BAR_11,
                       badge_extra=pill(ic("home") + " Support at Home (Enquiry Interest)", "blue", cls="lg"))


def ncl_estimates():
    lst = card(None, '<div class="row">%s<a class="ibtn" href="#">%s</a></div>' % (inp("", "Search estimates...", icon="search"), ic("filter")) +
               '<a class="elist on" href="%s">%s<div><b>EST-000567</b> %s<small>Support at Home – Services Estimate</small><small>Created: 25 Nov 2026, 10:45am</small></div>%s</a>' % (
                   L(ENN + "3.html"), ic("calc"), pill("Draft", "purple"), ic("chev-r")))
    items = [["1", "<b>Domestic Assistance</b><small>DA-001</small>", pill(ic("user") + " Independence", "blue"), "Hour", "12.00", "$50.00", "$600.00", ic("more-v")],
             ["2", "<b>Occupational Therapy – Home Visit</b><small>OT-HV-001</small>", pill(ic("stetho") + " Clinical", "purple"), "Hour", "4.00", "$180.00", "$720.00", ic("more-v")],
             ["3", "<b>Meal Preparation</b><small>MP-001</small>", pill(ic("utensils") + " Daily Living", "yellow"), "Hour", "8.00", "$145.00", "$1,160.00", ic("more-v")]]
    detail = card(None, '<div class="row">%s<div><div class="row"><b class="eh-n">Estimate: EST-000567</b>%s</div><small>Support at Home (SAH) – Preliminary Service Estimate</small></div></div>' % (
        '<span class="th2-ic">%s</span>' % ic("calc"), pill("Draft", "purple")) +
        '<div class="emeta">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in [
            ("user", "Client", "Emily Wilson (Prospective)"), ("home", "Program", "Support at Home (SAH)"), ("calendar", "Estimate Date", "25 Nov 2026"),
            ("calendar", "Valid To", "09 Dec 2026"), (None, "Status", pill("Draft", "purple"))]) +
        '<div class="fsnap four">%s</div>' % "".join('<div class="%s">%s<span><small>%s</small><b>%s</b></span></div>' % (c, ic(i), k, v) for c, i, k, v in [
            ("blue", "layers", "Total Estimate", "$2,480.00"), ("orange", "calendar", "Client Contribution", "Pending Assessment"),
            ("green", "card", "SAH Funding (Indicative)", "Pending Assessment"), ("blue", "pie", "Funding Balance (Indicative)", "Pending Assessment")]) +
        '<b class="ink small" style="display:block;margin:10px 0 4px">%s Service Items (3)</b>' % ic("list") +
        table(["#", "Service", "Category", "Unit", "Qty (4 wks)", "Unit Price", "Amount", ""], items, "v2t compact") +
        '<div class="g mt" style="--cols:1.3fr 1fr">%s%s</div>' % (
            callout("Estimate Notes", '<ul><li>Preliminary estimate based on initial enquiry and discussed care needs.</li><li>Funding eligibility and client contribution are pending SAH assessment.</li>'
                    '<li>Services, hours and rates are indicative and can be adjusted after assessment.</li></ul>'),
            '<dl class="kv tot">%s</dl>' % "".join("<dt>%s</dt><dd>%s</dd>" % (k, v) for k, v in [
                ("<b>Total Estimate</b>", "<b>$2,480.00</b>"), ("Client Contribution", "Pending Assessment"), ("<b>SAH Funding (Indicative)</b>", "<b>Pending Assessment</b>")])))
    content = tab_head("calc", "Estimates (1)", "Service costings and funding forecast for this enquiry.",
                       btn("Create Estimate", ENN + "1.html", icon="plus") + btn("Link Existing Estimate", None, icon="link") +
                       menu_btn("More", [("download", "Export", None)])) + g("280px minmax(0,1fr)", lst, detail)
    return ew_record_a("Estimates", "Estimates", content, NCL_TABS_A)


def ncl_documents():
    docs = [("file-pdf", "GP Referral – Emily Wilson.pdf", ("Referral", "purple"), "Sarah Chen", "25 Nov 2026, 10:48am", "289 KB"),
            ("file-pdf", "Initial Assessment (Draft).pdf", ("Assessment", "green"), "Sarah Chen", "25 Nov 2026, 11:15am", "1.2 MB"),
            ("file-pdf", "Consent to Contact &amp; Share Info.pdf", ("Form / Consent", "yellow"), "Emily Wilson", "25 Nov 2026, 11:30am", "356 KB"),
            ("mail", "Email – SAH Information Pack.eml", ("Correspondence", "blue"), "Sarah Chen", "25 Nov 2026, 11:34am", "186 KB")]
    rows = [['<span class="row">%s%s</span>' % (ic(i, "red" if i == "file-pdf" else "blue2"), n), pill(t, c, cls="lg"), pill("SAH", "blue"), who, d, sz,
             '<a class="ibtn" href="#">%s</a>' % ic("more")] for i, n, (t, c), who, d, sz in docs]
    left = mini_stats([("folder", "blue", "4", "Total Documents"), ("check", "green", "1", "Assessment"), ("file", "purple", "1", "Referral"),
                       ("clipboard", "orange", "1", "Form / Consent"), ("mail", "blue", "1", "Correspondence")]) + \
        card(None, '<div class="row">%s%s%s%s</div>' % (inp("", "Search documents...", icon="search", w="190px"), menu_btn("Filter", [], icon="filter", size="sm"),
                                                        sel_("All Programs", w="140px"), sel_("All Document Types", w="160px")) +
             table(["Document Name", "Document Type", "Program", "Uploaded By", "Uploaded Date", "Size", "Actions"], rows, "v2t compact", check=True, sel=0)).replace('class="card ', 'class="card mt ')
    preview = card(None, '<div class="row"><b class="ink">%s GP Referral – Emily Wilson.pdf</b><span class="sp"></span>%s</div>' % (ic("file-pdf", "red"), ic("x")) +
                   '<div class="seg2 full mt-s"><span class="on">Preview</span><span>Details</span></div>' +
                   '<div class="pdfp"><div class="pg"><div class="row"><span class="ib sm">%s</span><b>General Practitioner Referral</b></div>'
                   '<dl><dt>Patient:</dt><dd>Emily Wilson</dd><dt>DOB:</dt><dd>14 Mar 1948</dd><dt>Referral for:</dt><dd>Support at Home (SAH) assessment</dd></dl>'
                   '<i></i><i></i><i></i><i class="short"></i></div><div class="pbar">%s Page 1 of 2 %s<span class="sp"></span>%s %s %s %s</div></div>' % (
                       ic("plus"), ic("chev-l"), ic("chev-r"), ic("minus"), ic("search"), ic("plus"), ic("grid")) +
                   '<div class="mt-s"></div>' + key_info([("Document Type:", None, "Referral"), ("Program:", None, "Support at Home (SAH)"),
                                                           ("File Name:", None, "GP Referral – Emily Wilson.pdf"), ("Uploaded By:", None, "Sarah Chen"),
                                                           ("Uploaded Date:", None, "25 Nov 2026, 10:48am"), ("File Size:", None, "289 KB")], "Document Information"))
    content = tab_head("folder", "Documents (4)", "All documents related to this enquiry, including referrals, assessments, forms and correspondence.",
                       btn("Upload Document", None, "primary", icon="plus", size="sm") + btn("Scan Document", None, icon="file", size="sm") +
                       btn("Create from Template", None, icon="file", size="sm") + menu_btn("More", [("download", "Download", None)], size="sm")) + \
        g("minmax(0,1fr) 270px", left, preview)
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
            "Documents (4)", "Internal Notes (1)", "History"]
    return ew_record_a("Documents", "Documents", content, tabs)


def ncl_notes():
    rows = [["25 Nov 2026,<br>11:40am", pill("Follow Up", "yellow", cls="lg"), "Book initial assessment<br>with care team", "Sarah Chen", '<a class="ibtn" href="#">%s</a>' % ic("more")],
            ["25 Nov 2026,<br>10:35am", pill("Care Team", "purple", cls="lg"), "Enquiry received and client<br>needs discussed", "Sarah Chen", '<a class="ibtn" href="#">%s</a>' % ic("more")]]
    left = mini_stats([("file", "blue", "2", "Total Notes"), ("check", "green", "0", "Action Required"), ("clock", "orange", "1", "Follow Up"), ("users", "purple", "1", "Care Team Note")]) + \
        card(None, '<div class="row">%s%s</div>' % (inp("", "Search notes...", icon="search", w="200px"), menu_btn("Filter", [], icon="filter", size="sm")) +
             table(["Note Date &amp; Time", "Note Type", "Summary", "By", ""], rows, "v2t compact", check=True, sel=0)).replace('class="card ', 'class="card mt ')
    det = card("Internal Note Details", kv([("Note Type:", pill("Follow Up", "yellow")), ("Note Date &amp; Time:", "25 Nov 2026, 11:40am"), ("Created By:", "Sarah Chen (Care Manager)"),
                                            ("Related To:", "ENQ-001246 – Booking service appointment &amp; funding advice"), ("Visibility:", ic("lock") + " Internal Use Only")], k="130px", cls="icons") +
               '<div class="rvs blue"><div class="rvs-h">%s<b>Note Content</b></div><div class="rvs-b"><ul class="dots"><li>Client confirmed interest in Support at Home (SAH) services.</li>'
               '<li>Book initial assessment (in-home) with care team.</li><li>Preferred time: Tue 2 Dec 2026, AM (to be confirmed).</li>'
               '<li>Prepare required information pack (services, funding and next steps) for discussion.</li></ul></div></div>'
               '<div class="rvs blue"><div class="rvs-h">%s<b>Next Actions</b></div><div class="rvs-b">%s</div></div>' % (
                   ic("file"), ic("calendar"), "".join('<div class="na"><input type="checkbox"><span>%s</span><small>%s Due: 28 Nov 2026</small></div>' % (t, ic("calendar")) for t in [
                       "Confirm assessment appointment with client", "Send information pack (SAH)"])),
               icon="clock", acts=btn("Edit", None, icon="pencil", size="sm") + '<a class="ibtn" href="#">%s</a>' % ic("more"), hcls="plain", cls="sub")
    content = tab_head("file", "Internal Notes (2)", "Private notes for internal use only (not visible to the client).",
                       btn("Add Internal Note", None, "primary", icon="plus") + menu_btn("Template", [("file", "Use template", None)], icon="file") + menu_btn("More", [("download", "Export", None)])) + \
        g("1fr 1.2fr", left, det)
    tabs = ["Overview", "Linked Clients (0)", "Interactions (2)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
            "Documents (1)", "Internal Notes (2)", "History"]
    return ew_record_a("Internal Notes", "Internal Notes", content, tabs)


def ncl_history():
    ev = [("calendar", "25 Nov 2026, 3:50 pm", "Appointment Added", "Initial Assessment – 02 Dec 2026, 10:00 AM – 10:45 AM", "Home visit – OT"),
          ("file", "25 Nov 2026, 3:45 pm", "Document Added", "GP Referral – Jordan Lee.pdf (324 KB)", "GP referral uploaded"),
          ("mail", "25 Nov 2026, 3:40 pm", "Interaction Added", "Email – client enquiry", "Client requested information"),
          ("file", "25 Nov 2026, 3:35 pm", "Internal Note Added", "Assessment arrangements", "Schedule assessment"),
          ("pencil", "25 Nov 2026, 3:30 pm", "Enquiry Updated", "Service request updated: OT and meal preparation", "Updated service details"),
          ("calendar", "25 Nov 2026, 3:25 pm", "Enquiry Created", "Enquiry ENQ-001246 created", "New enquiry from website")]
    colors = dict(ACT_COLORS, **{"Enquiry Updated": ("file", "blue")})
    rows = [['<span class="row">%s%s</span>' % (ic(i, "blue2"), d), pill(ic(colors[t][0]) + " " + t, colors[t][1], cls="lg"), det,
             '<span class="row">%s Sarah Chen</span>' % av("SC", "sm slate"), n] for i, d, t, det, n in ev]
    content = tab_head("history", "History &amp; Audit (12)", "Complete activity history and audit trail for this enquiry, including changes, actions and key events.",
                       sel_("All Activity Types", w="160px") + sel_("All Users", w="150px") + inp("From – To", icon="calendar", w="160px")) + \
        mini_stats([("clipboard", "blue", "12", "Total Events"), ("check", "green", "1", "Created"), ("pencil", "blue", "3", "Updated"), ("chat", "purple", "1", "Interaction Added"),
                    ("calendar", "blue", "1", "Appointment Added"), ("file", "blue", "4", "Documents Added"), ("file", "purple", "3", "Internal Notes Added")]).replace('class="mstats"', 'class="mstats sm7"') + \
        table(["Date &amp; Time", "Activity", "Details", "By", "Notes"], rows, "v2t compact") + \
        '<div class="row between mt-s"><span class="small">Showing 1 – 6 of 12 events</span><div class="pages"><span>%s</span><span class="on">1</span><span>2</span><span>%s</span></div></div>' % (
            ic("chev-l"), ic("chev-r"))
    tabs = ["Overview", "Linked Clients (2)", "Interactions (1)", "Linked Enquiries (0)", "Appointments (1)", "Estimates (1)", "Fees & Invoices (0)",
            "Documents (1)", "Internal Notes (1)", "History"]
    bar = [("clipboard", "Enquiry No.", "ENQ-001246"), (None, "Enquiry Title", "Booking service appointment &amp; funding / budget advice"),
           ("calendar", "Created On", "25 Nov 2026, 3:25pm"), ("user", "Created By", "Sarah Chen"), (None, "Priority", '<span class="sdot orange"></span>Medium')]
    right = '<div class="rs-rcol"><div class="row">%s <a class="blue" href="#">%s</a></div><div>%s</div></div>' % (
        pill("Program: <b>Support at Home (SAH)</b>", "purple", "home"), ic("ext"), status_dot("Status: <b>New</b>"))
    return ew_record_a("History & Audit", "History", content, tabs, desc="View and manage enquiry details, interactions, appointments, documents and history.",
                       strip_right=right, bar_items=bar)


def ncl_edit_modal():
    inner = ('<div class="ovh">%s<div><h2>Edit New Client Details</h2><p>Update prospective client details captured during the enquiry.</p></div>'
             '<div class="cbox">%s<span class="sp"></span>%s</div><a class="x" href="%s">%s</a></div>') % (
        '<span class="th2-ic">%s</span>' % ic("pencil"), EW_WHO, pill("Prospective Client", "purple", cls="lg"), L(NCL["7"]), ic("x"))
    left = card("Client Details", form([fld("First Name", inp("Emily"), req=True), fld("Last Name", inp("Wilson"), req=True), fld("Preferred Name", inp("Emily")),
                                        fld("Date of Birth", inp("14/08/1986", icon="calendar"), req=True), fld("Gender", sel_("Female"), req=True),
                                        fld("Phone", inp("0412 555 210", icon="phone"), req=True), fld("Email", inp("emily.wilson@email.com", icon="mail"), req=True, span=3),
                                        fld("Address", inp("Parramatta NSW 2150", icon="pin"), req=True, span=3)], "1fr 1fr 1fr") +
                form([fld("Preferred Contact Method", sel_("Phone"), req=True), fld("Best Contact Time", sel_("Morning"), req=True)], "1fr 1fr").replace('class="form"', 'class="form mt-s"'),
                icon="user", hcls="plain", cls="sub")
    ctx = card("Enquiry Context", stack(fld("Record Type", inp("New Client Enquiry", icon="lock", ro=True)),
                                        form([fld("Source", sel_("Phone"), req=True), fld("Referred By", sel_("Self"), req=True)], "1fr 1fr"),
                                        fld("Program Interest", sel_("Support at Home (SAH)"), req=True),
                                        fld("%ss" % REASON, '<div class="row">%s</div>' % "".join('<span class="rchk %s">%s%s</span>' % (c, '<input type="checkbox" checked>', t) for t, c in [
                                            ("Booking /<br>Appointment", "blue"), ("Funding /<br>Budget", "yellow"), ("General<br>Enquiry", "purple")]), req=True),
                                        fld("Status", '<span class="pill purple lg" style="width:110px">%s New</span>' % ic("lock"))), icon="layers", hcls="plain", cls="sub")
    notes = card("Notes / Amendments", fld("Update Notes", ta("", "Add clarifications to client details or corrections captured after the initial enquiry.", count="0 / 1,000", h="70px"), req=True),
                 icon="file", hcls="plain", cls="sub")
    ro = card("Read-only Information", kv([("Enquiry No.:", "ENQ-001246"), ("Created:", "25 Nov 2026"), ("Created By:", "Sarah Chen"),
                                           ("Conversion Status:", pill("Not yet converted", "gray", cls="lg"))], k="130px", cls="lines"), icon="info", hcls="plain", cls="sub")
    body = g("1.15fr 1fr", left, ctx) + g("1.15fr 1fr", notes, ro)
    footer = '<a class="lnk u row" href="%s" style="margin-right:auto">%s View Full Enquiry</a>%s%s' % (L(NCL["7"]), ic("ext"), btn("Cancel", NCL["7"], size="lg"),
                                                                                                btn("Save Changes", NCL["7"], "primary", size="lg", icon="save"))
    modal = inner + '<div class="ovb">%s</div><div class="ovf">%s</div>' % (body, footer)
    return ncl_b("Edit New Client Details", "Overview", ncl_overview_content(), NCL_TABS_B).replace("</main>", overlay(modal, "modal", "min(820px, 66vw)") + "</main>", 1)


# ---------------------------------------------------------------------------
# New Supplier — Sunrise Community Care Pty Ltd, ENQ-001358
# ---------------------------------------------------------------------------
NS = {k: ENS + "%s.html" % k for k in ["1", "2", "3", "4", "5", "6", "7", "7.1", "7.2", "7.3", "7.4", "8", "8.1", "8.2", "8.3", "8.4", "8.5",
                                       "9", "10", "11", "12", "13", "14", "15", "16"]}


def ns_search():
    return enquiry_search("supplier", False)


NS_STEPS = [NS["1"], NS["2"], NS["3"], NS["4"], NS["5"]]
WIZ_NS = ["Search", "Verify Identity &amp; Authority", REASON, "Enquiry Details", "Review &amp; Create"]
SR_STRIP_2 = dict(icon="building", name="Sunrise Community Care Pty Ltd", badge="New Supplier",
                  meta=[("id", "ABN: 63 482 917 540"), ("phone", "02 8824 5610"), ("mail", "admin@sunrisecommunitycare.com.au"), ("pin", "Parramatta NSW 2150")],
                  right=pill(ic("users") + " Service Provider", "purple", cls="lg"))
SR_STRIP = dict(icon="building", name="Sunrise Community Care Pty Ltd", badge="Prospective Supplier", badge_color="purple",
                meta=[("id", "ABN: 63 987 654 321"), ("phone", "02 8765 4321"), ("mail", "info@sunrisecommunitycare.com.au")],
                right='<div class="rs-rcol"><div>%s</div><div>%s</div></div>' % (pill("Supplier Category: <b>Service Provider</b>", "blue", "id"), status_dot("Status: <b>New Enquiry</b>")))
SR_KEY = [("Organisation", "user", "Sunrise Community Care Pty Ltd"), ("ABN", "id", "63 987 654 321"), ("Category", "sitemap", "Service Provider"),
          ("Status", None, status_dot("New Enquiry"))]
NS_TILES = [REASON_TILES[0], REASON_TILES[1],
            ("handshake", "blue", "Commercial<br>Agreement", "Discuss or establish a commercial agreement (e.g. pricing, terms, service scope)."),
            ("users", "purple", "Capacity /<br>Availability", "Check service capacity, availability, locations, or start date."),
            ("link", "green", "Referral /<br>Partnership", "Discuss a referral arrangement or partnership opportunity."),
            REASON_TILES[5], REASON_TILES[6], REASON_TILES[7], REASON_TILES[8], REASON_TILES[9]]
NS_SEL = [("calendar", "blue", "Booking / Appointment"), ("coins", "yellow", "Funding / Budget"), ("handshake", "blue", "Commercial Agreement"),
          ("users", "purple", "Capacity / Availability"), ("link", "purple", "Referral / Partnership")]


def ns_sel_card():
    return card("Selected %ss <small>(5)</small>" % REASON, '<div class="selt">%s</div>' % "".join(
        '<div class="selt-r %s">%s<b>%s</b>%s</div>' % ("purple" if i % 2 else "blue", ic(icn), t, ic("x")) for i, (icn, c, t) in enumerate(NS_SEL)),
        icon="calendar", hcls="plain", cls="side")


def sup_workflow(steps, chain=True):
    out = ['<div class="wf"><div class="wf-b">New Supplier Enquiry</div>', _FORK,
           '<div class="wf-two"><div class="wf-b green">Existing Supplier<br>(Update Profile)</div><div class="wf-b purple">New Supplier<br>(Create Profile)</div></div>', _JOIN]
    for i, (lab, st) in enumerate(steps):
        if i:
            out.append(_DOWN)
        out.append('<div class="wf-b wide %s">%s%s</div>' % (st, ic("check-circle") if st == "done" else "", lab))
    if chain:
        out.append('<div class="wf-chain"><span>New</span>→<span>Assigned</span>→<span>In Progress</span>→<span>Waiting</span></div>')
    out.append("</div>")
    return card("Enquiry Workflow", "".join(out), icon="sitemap", hcls="plain", cls="side")


def hfld(icon, label, control, req=False):
    """Horizontal field: icon, label on the left, control on the right."""
    return '<div class="hfld">%s<label>%s%s</label>%s</div>' % (ic(icon), label, ' <span class="req">*</span>' if req else "", control)


def ns_verify():
    rows = lambda items: '<div class="hflds">%s</div>' % "".join(hfld(i, l, c, r) for i, l, c, r in items)
    a_ = card("A. Contact Details (Enquirer)", rows([("user", "Contact Name", inp("Melissa Tran"), True), ("briefcase", "Role / Position", inp("Operations Manager"), True),
                                                     ("phone", "Phone", inp("0419 775 240"), True), ("mail", "Email", inp("melissa.tran@sunrisecommunitycare.com.au"), True),
                                                     ("chat", "Preferred Contact Method", sel_("Phone"), True), ("clock", "Best Contact Time", sel_("Morning (9:00am - 12:00pm)"), True)]),
              icon="user", hcls="plain", cls="sub")
    b_ = card("B. Identity Verification", stack(icon_fld("id", "Verification Method", sel_("Business Email Verification"), True),
                                                callout("Verification Details", '<div class="tk on">%sVerification link sent to melissa.tran@sunrisecommunitycare.com.au</div>'
                                                        '<div class="tk on">%sPhone callback to main office completed</div>' % (ic("check"), ic("check")), "", "mail"),
                                                callout("Identity Verified", "Business email confirmed at 30 Nov 2026, 12:05pm.", "ok", "check-circle")),
              icon="shield", hcls="plain", cls="sub")
    c_ = card("C. Authority to Enquire", rows([("tag", "Authority Type", sel_("Supplier Representative"), True), ("briefcase", "Role / Position", sel_("Operations Manager"), True),
                                               ("clip", "Authority Evidence", '<div class="fchip">%s<b>Authorisation_Email.pdf</b><small>(286 KB)</small>%s%s</div>' % (
                                                   ic("file-pdf", "red"), ic("x"), ic("download", "blue2")), True),
                                               ("file", "Consent / Authority Note", ta("Authorised by Director to discuss service capability and onboarding."), True)]) +
              callout("Authority Confirmed", "Enquirer is authorised to make enquiries on behalf of Sunrise Community Care Pty Ltd.", "ok", "check-circle"),
              icon="tag", hcls="plain", cls="sub")
    d_ = card("D. Verification Summary", '<div class="vsum v5">%s</div>' % "".join('<div class="vs %s">%s<b>%s</b><span>%s</span></div>' % (c, ic(i), t, v) for i, t, v, c in [
        ("shield", "Identity", "Verified<br>(Business Email)", "green"), ("user", "Contact<br>Details", "Confirmed", ""), ("users", "Relationship", "Supplier<br>Representative", "purple"),
        ("tag", "Authority", "Confirmed", "green"), ("file", "Evidence", "Provided<br>(Email)", "purple")]), icon="layers", hcls="plain", cls="sub")
    main = rec_strip(SR_STRIP_2) + '<div class="sh3"><h2>Verify Contact / Authority</h2><p>Confirm the enquirer\'s identity, relationship to the supplier and their authority to make this enquiry.</p></div>' + \
        g("1fr 1fr", stack(a_, c_), stack(b_, d_)) + foot(btn("Back to Search", NS["1"], size="lg"), btn("Next: %s" % REASON, NS["3"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ, 2, NS_STEPS),
            key_info([("Supplier", None, "Sunrise Community Care Pty Ltd"), ("ABN", None, "63 482 917 540"), ("Category", None, pill(ic("users") + " Service Provider", "purple")),
                      ("Status", None, pill("New Supplier", "green"))]),
            guidance("Verification Guidance", ["Confirm the enquirer's contact details.", "Verify the enquirer's identity using business email or phone verification.",
                                               "Confirm their relationship to the supplier organisation.", "Obtain and record evidence of authority to make this enquiry."], "check-circle"),
            workflow_steps([("Verify Contact / Authority", "")]).replace("(Client / Supplier)", "(Link to Existing)").replace("(Client / Broker /<br>Supplier)", "(Create New)")]
    return wizard_page("New Enquiry — Verify Contact / Authority", EC_CRUMBS, EC_SUB, 2, main, side, NS_STEPS, head_icon="building")


def ns_reason():
    rows = [("calendar", "blue", "Booking /<br>Appointment", "New Service Booking", ("Preferred Date / Range", '<div class="inp">%s From 15 Dec 2026 &nbsp;–&nbsp; <span class="blue">To</span> 31 Dec 2026</div>' % ic("calendar")), ("Medium", "orange")),
            ("coins", "yellow", "Funding /<br>Budget", "Funding &amp; Budget Enquiry", ("Topic", sel_("Eligibility / Budget Review")), ("Medium", "orange")),
            ("handshake", "blue", "Commercial<br>Agreement", "New Commercial Agreement", ("Topic", sel_("Pricing / Service Rates")), ("High", "red")),
            ("users", "purple", "Capacity /<br>Availability", "Service Capacity Enquiry", ("Topic", sel_("Capacity / Intake / Coverage", icon="circle")), ("Medium", "orange")),
            ("link", "green", "Referral /<br>Partnership", "Referral Partnership", ("Topic", sel_("Referral Arrangement")), ("Medium", "orange"))]
    sel_rows = "".join('<div class="selrow"><div class="sr-name %s">%s<b>%s</b></div>%s%s%s<a class="sr-del" href="#">%s</a></div>' % (
        "purple" if c in ("purple", "yellow") else "blue", ic(i), t, fld("Enquiry Sub-Type", sel_(sub), req=True), fld(f2[0], f2[1]),
        fld("Priority", sel_('<span class="sdot %s"></span>%s' % (pc, pr)), req=True), ic("trash")) for i, c, t, sub, f2, (pr, pc) in rows)
    selected = card("Selected %ss <small>(5)</small>" % REASON, sel_rows +
                    '<div class="row top mt">%s<div style="flex:1"><b class="small ink">Enquiry Summary</b> <span class="muted small">(optional)</span>%s</div></div>' % (
                        ic("chat"), ta("Discuss a commercial agreement, service capacity and referral partnership. Also seeking funding and to book a service meeting in the next 2 weeks.", count="132 / 1,000")),
                    icon="list", sub="Provide key details for each selected enquiry reason.", acts=btn("Add Another %s" % REASON, None, icon="plus", size="sm"), hcls="plain", cls="sub")
    main = rec_strip(SR_STRIP) + card(None, section_head("layers", "Step 3: %s" % REASON,
                                                          "Select one or more main reasons for this enquiry. The enquiry can include multiple reasons (e.g. commercial agreement and capacity).") +
                                       '<p class="small b ink" style="margin:6px 0">A. Select %s(s) (multiple selection)</p>' % REASON + reason_tiles({0, 1, 2, 3, 4}, NS_TILES) +
                                       '<div class="mt"></div>' + selected) + \
        foot(btn("Back: Verify Identity &amp; Authority", NS["2"], size="lg", icon="arrow-l"), btn("Next: Enquiry Details", NS["4"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ_NS, 3, NS_STEPS), key_info(SR_KEY), ns_sel_card(),
            sup_workflow([("Verify Identity &amp; Authority", ""), (REASON, ""), ("Capture Enquiry", "on")])]
    return wizard_page("New Enquiry — New Supplier — %s" % REASON, [("Enquiries", HOME), ("New Supplier", None)],
                       "Create a new supplier enquiry and capture key details for assessment and engagement.", 3, main, side, NS_STEPS,
                       head_icon="building", head_title="New Enquiry – New Supplier", labels=WIZ_NS)


NS_DET_SEL = [("handshake", "blue", "Service Provision / Delivery"), ("coins", "yellow", "Pricing / Rates"), ("handshake", "purple", "Commercial Agreement"),
              ("calendar", "green", "Capacity / Coverage"), ("link", "red", "Referral Partnership")]


def ns_det_sel_card(title="Selected %ss <small>(5)</small>" % REASON):
    return card(title, '<div class="selt">%s</div>' % "".join(
        '<div class="selt-r %s">%s<b>%s</b>%s</div>' % (c, ic(i), t, ic("x")) for i, c, t in NS_DET_SEL), icon="calendar", hcls="plain", cls="side")


def note_inp(value, count):
    return '<div class="inp nin"><input value="%s"><span class="cnt2">%s</span></div>' % (value, count)


def dsec_raw(icon, color, title, right, cls=""):
    """A coloured label tile on the left and any content on the right."""
    return '<div class="dsec %s"><div class="dsec-l %s">%s<b>%s</b></div><div class="dsec-r">%s</div></div>' % (cls, color, ic(icon), title, right)


def dsec(icon, color, title, top, cols, notes):
    """A detail section: coloured label tile on the left, a row of fields and a notes line on the right."""
    return dsec_raw(icon, color, title, form(top, cols) + fld(notes[0], note_inp(notes[1], notes[2])))


def tag_sel(tags):
    return '<div class="inp sel tagsel">%s<span style="flex:1"></span>%s</div>' % ("".join('<span class="tg">%s%s</span>' % (t, ic("x")) for t in tags), ic("chev-d"))


def ns_details():
    secs = [
        dsec("users", "blue", "1. Service Provision / Delivery",
             [fld("Services Proposed", tag_sel(["Personal Care", "Domestic Assistance", "Allied Health"]), req=True),
              fld("Proposed Start", inp("15 Jan 2027", icon="calendar"), req=True)], "2fr 1fr",
             ("Service Delivery Notes", "Can provide home care and allied health services across Western Sydney.", "74 / 500")),
        dsec("coins", "yellow", "2. Pricing / Rates",
             [fld("Pricing Approach", sel_("Proposed Service Rates"), req=True), fld("GST Treatment", sel_("GST Exclusive"), req=True),
              fld("Travel / Other Charges", sel_("Per km (e.g. $0.85/km)"))], "1fr 1fr 1fr",
             ("Pricing Notes", "Indicative rates provided for core services. Formal pricing to be confirmed in commercial agreement.", "89 / 500")),
        dsec("handshake", "purple", "3. Commercial Agreement",
             [fld("Agreement Type", sel_("New Commercial Agreement"), req=True), fld("Proposed Term", sel_("12 months"), req=True),
              fld("Payment Terms", sel_("30 days from invoice"), req=True)], "1fr 1fr 1fr",
             ("Agreement Notes", "To establish service terms, pricing, KPIs and reporting requirements.", "60 / 500")),
        dsec("calendar", "green", "4. Capacity / Coverage",
             [fld("Service Coverage / Area", sel_("Western Sydney (Fairfield, Liverpool, Bankstown)"), req=True),
              fld("Current Capacity", sel_("Accepting new referrals"), req=True), fld("Estimated Capacity", inp("Up to 50 clients", icon="users"))], "1.6fr 1fr 1fr",
             ("Capacity Notes", "Confirmed operational capacity and workforce available for new clients from Jan 2027.", "76 / 500")),
        dsec("link", "red", "5. Referral Partnership",
             [fld("Referral Arrangement", sel_("Referral Partner"), req=True),
              fld("Proposed Referral Fee", '<div class="row" style="gap:6px">%s%s</div>' % (inp("300.00", pre="$"), sel_("per conversion"))),
              fld("Referral Process", sel_("Via ATS Enquiry / Referral"))], "1fr 1.3fr 1fr",
             ("Referral Notes", "Interested in a referral partnership to receive suitable client referrals for home care services.", "88 / 500"))]
    main = rec_strip(SR_STRIP) + card(None, section_head("file", "Step 4: Enquiry Details", "Capture the key details for each selected enquiry reason from the supplier.") +
                                       '<div class="dsecs">%s</div>' % "".join(secs)) + \
        foot(btn("Back: %s" % REASON, NS["3"], size="lg", icon="arrow-l"), btn("Next: Review &amp; Create", NS["5"], "primary", size="lg", icon_r="arrow-r"))
    side = [vprogress("Enquiry Progress", WIZ_NS, 4, NS_STEPS), ns_det_sel_card(), key_info(SR_KEY),
            sup_workflow([("Verify Contact &amp; Authority", ""), (REASON, ""), ("Capture Enquiry", "on")])]
    return wizard_page("New Enquiry — New Supplier — Enquiry Details", [("Enquiries", HOME), ("New Supplier", None)],
                       "Create a new supplier enquiry and capture key details for assessment and engagement.", 4, main, side, NS_STEPS,
                       head_icon="building", head_title="New Enquiry – New Supplier", labels=WIZ_NS)


def ns_review():
    summary = dsec_raw("file", "plain", "A. Enquiry Summary", kvc([
        ("Enquiry Subject:", "Commercial agreement, capacity and referral partnership"), ("Priority:", '<span class="sdot orange"></span><span class="orange">Medium</span>'),
        ("Requested Action:", "Set up meeting")], 3), "flat")
    det = [("users", "blue", "1. Service Provision / Delivery", [("Services:", "Personal Care, Domestic Assistance, Allied Health"), ("Start:", ic("calendar") + " 15 Jan 2027"),
                                                                  ("Notes:", "Provide home care and allied health services across Western Sydney.")]),
           ("coins", "yellow", "2. Pricing / Rates", [("Approach:", "Proposed Service Rates"), ("GST:", "GST Exclusive"), ("Travel:", "$0.85 per km"),
                                                     ("Notes:", "Indicative rates provided. Formal pricing to be confirmed in commercial agreement.")]),
           ("handshake", "purple", "3. Commercial Agreement", [("Type:", "New Commercial Agreement"), ("Term:", "12 months"), ("Payment:", "30 days from invoice"),
                                                               ("Notes:", "To establish service terms, pricing, KPIs and reporting requirements.")]),
           ("calendar", "green", "4. Capacity / Coverage", [("Coverage:", "Western Sydney<br>(Fairfield, Liverpool, Bankstown)"), ("Capacity:", "Accepting new referrals"),
                                                            ("Estimated:", ic("users") + " Up to 50 clients"), ("Notes:", "Confirmed operational capacity and workforce available from Jan 2027.")]),
           ("link", "red", "5. Referral Partnership", [("Arrangement:", "Referral Partner"), ("Referral Fee:", "$300.00 per conversion"), ("Process:", "Via ATS Enquiry / Referral"),
                                                      ("Notes:", "Interested in a referral partnership to receive suitable client referrals for home care services.")])]
    rows = "".join(dsec_raw(i, c, t, '<div class="kvc rv4">%s</div>' % "".join('<div><small>%s</small>%s</div>' % kv_ for kv_ in items), "slim") for i, c, t, items in det)
    details = '<div class="sh4">%s<b>B. %s Details (5)</b></div><div class="dsecs">%s</div>' % (ic("layers"), REASON, rows)
    files = "".join('<div class="frow">%s<b>%s</b><small>(%s)</small><span style="flex:1"></span>%s%s</div>' % (ic("file", "blue2"), n, sz, ic("download", "blue2"), ic("trash"))
                    for n, sz in [("Sunrise_Capability_Statement.pdf", "1.2 MB"), ("Indicative_Pricing_Rates.pdf", "526 KB")])
    att = card("C. Attachments <small>(Optional)</small>", files + btn("Add Attachment", None, icon="plus", size="sm"), icon="clip", hcls="plain", cls="sub")
    asg = card("D. Assignment &amp; Next Action", form([fld("Assigned Team", sel_("Procurement / Supplier"), req=True), fld("Responsible Staff", sel_("Sarah Chen"), req=True),
                                                        fld("Target Response Date", inp("22 Dec 2026", icon="calendar"), req=True), fld("Follow Up", sel_("Schedule Meeting"))], "1fr 1fr"),
               icon="users", hcls="plain", cls="sub")
    main = rec_strip(SR_STRIP) + card(None, section_head("file", "Step 5: Review &amp; Create", "Review all enquiry information below and create the supplier enquiry.") +
                                       '<div class="dsecs">%s</div>' % summary + details) + g("1fr 1fr", att, asg) + \
        foot(btn("Back: Enquiry Details", NS["4"], size="lg", icon="arrow-l"), btn("Create Enquiry", NS["6"], "primary", size="lg", icon_r="check"))
    side = [vprogress("Enquiry Progress", WIZ_NS, 5, NS_STEPS), key_info(SR_KEY), ns_det_sel_card(),
            sup_workflow([("Verify Identity &amp; Authority", ""), (REASON, ""), ("Capture Enquiry", "")])]
    return wizard_page("New Enquiry — New Supplier — Review & Create", [("Enquiries", HOME), ("New Supplier", None)],
                       "Review the enquiry details and create the enquiry record.", 5, main, side, NS_STEPS,
                       head_icon="building", head_title="New Enquiry – New Supplier", labels=WIZ_NS)


def ns_created():
    banner = ('<div class="okbanner">%s<div><h2>Enquiry Created Successfully</h2><p>The enquiry has been created and is now in <b>Assigned</b> status.</p></div>'
              '<div class="okb-box">%s<div><small>Enquiry No.</small><b>ENQ-001358</b></div></div>'
              '<div class="okb-box">%s<div><small>Status</small>%s</div></div></div>') % (
        '<span class="ib green lg">%s</span>' % ic("check"), ic("clipboard"), ic("layers"), pill("Assigned", "purple", cls="lg"))
    summ = ('<div class="esum"><div><small>Enquiry Title</small><b>New supplier enquiry - service delivery, pricing and partnership discussion</b></div>'
            '<div>%s<span><small>Created On</small>30 Nov 2026, 3:58pm</span></div><div>%s<span><small>Created By</small>Sarah Chen</span></div>'
            '<div><span class="sdot orange"></span><span><small>Priority</small><b>Medium</b></span></div></div>') % (ic("calendar"), ic("user"))
    contact = card("Contact &amp; Authority", kv([("Contact Name", "Amanda Tran"), ("Phone", ic("phone") + " 02 8765 4321"),
                                                  ("Email", ic("mail") + " amanda.tran@sunrisecommunitycare.com.au"), ("Authority", ic("users") + " Supplier Representative"),
                                                  ("Verification", ic("check-circle", "green") + " Email verified"), ("Relationship", "Business Development Manager")],
                                                 k="100px", cls="lines icons"), icon="user", hcls="plain", cls="sub")
    reasons = card("%s(s)" % REASON, '<div class="rgrid">%s</div>' % "".join(
        '<div class="rgi %s">%s<b>%s</b>%s</div>' % (c, ic(i), t, ic("check-circle")) for i, c, t in [
            ("users", "blue", "Service Provision /<br>Delivery"), ("coins", "yellow", "Pricing / Rates"), ("handshake", "purple", "Commercial<br>Agreement"),
            ("calendar", "green", "Capacity /<br>Coverage"), ("link", "red wide", "Referral Partnership")]), icon="layers", hcls="plain", cls="sub")
    req = card("Request Details", '<div class="rqt">%s</div>' % "".join(
        '<div class="rqt-k %s">%s<b>%s</b></div><div class="rqt-v">%s</div>' % (c, ic(i), t, v) for i, c, t, v in [
            ("users", "blue", "Service Provision / Delivery", "Personal Care, Domestic Assistance, Allied Health"),
            ("coins", "yellow", "Pricing / Rates", "Indicative service rates, GST Exclusive, Travel $0.85/km"),
            ("handshake", "purple", "Commercial Agreement", "New Commercial Agreement, 12 month term, 30 days from invoice"),
            ("calendar", "green", "Capacity / Coverage", "Western Sydney - Fairfield, Liverpool, Bankstown; accepting new referrals; capacity up to 50 clients"),
            ("link", "red", "Referral Partnership", "Referral partner arrangement; proposed referral fee $300.00 per conversion")]), icon="calendar", hcls="plain", cls="sub")
    notes = card(None, '<div class="row top">%s<div><b class="ink">Notes / Request Details</b><p class="small" style="margin:4px 0 0">Sunrise Community Care Pty Ltd would like to discuss service delivery, pricing, a new commercial agreement, service capacity across Western Sydney, and a referral partnership opportunity.</p></div></div>' % ic("file"))
    main = rec_strip(SR_STRIP) + banner + card("Enquiry Summary", summ, icon="clipboard", acts=btn("View Enquiry", NS["7"], icon_r="ext", size="sm"), hcls="plain") + \
        g("1fr 1.15fr", contact, reasons) + req + notes + \
        foot(btn("Create Another Enquiry", NEWENQ, size="lg", icon="arrow-l"), btn("Go to Enquiry Record", NS["7"], "primary", size="lg", icon_r="arrow-r"))
    created = key_info([("Enquiry No.", None, "ENQ-001358"), ("Organisation", "user", "Sunrise Community Care Pty Ltd"), ("ABN", "id", "63 987 654 321"),
                        ("Category", "layers", "Service Provider"), ("%ss" % REASON, "layers", pill("5 selected", "purple")),
                        ("Status", None, status_dot(pill("Assigned", "purple"))), ("Priority", None, status_dot("<b>Medium</b>", "orange")),
                        ("Created By", "user", "Sarah Chen"), ("Created On", "calendar", "30 Nov 2026, 3:58pm")], "Enquiry Details (Created)")
    acts = card("Next Actions", stack(btn("View Enquiry", NS["7"], "primary", icon_r="ext", size="lg").replace('class="btn', 'class="btn block'),
                                      *[btn(t, tg, icon=i).replace('class="btn', 'class="btn block') for i, t, tg in [
                                          ("users", "Assign to Team / Commercial Team", NS["7"]), ("chat", "Add Interaction / Note", NS["9"]),
                                          ("calendar", "Schedule Follow-up", NS["11"]), ("file", "Open Commercial Agreement", NS["12"])]]),
                icon="bolt", color="yellow", hcls="plain", cls="side")
    side = [vprogress("Enquiry Progress", WIZ_NS, 6, NS_STEPS, final=True), created, acts]
    return wizard_page("Create Enquiry — ENQ-001358 created", [("Enquiries", HOME), ("New Supplier", None)],
                       "Create a new enquiry or link to an existing client, supplier or broker.", 6, main, side, NS_STEPS,
                       head_icon="building", head_title="New Enquiry – New Supplier", labels=WIZ_NS)


# ---------------------------------------------------------------------------
# New Supplier — enquiry record (second style, Convert to Supplier)
# ---------------------------------------------------------------------------
NS_TARGETS = {"Overview": NS["7"], "Linked Clients & Contacts": NS["8"], "Interactions": NS["9"], "Linked Enquiries": NS["10"], "Appointments": NS["11"],
              "Commercial Agreements": NS["12"], "Fees & Invoices": NS["13"], "Documents": NS["14"], "Internal Notes": NS["15"], "History & Audit": NS["16"]}
NS_TABS = ["Overview", "Linked Clients & Contacts (0)", "Interactions (4)", "Linked Enquiries (0)", "Appointments (1)", "Commercial Agreements (0)",
           "Fees & Invoices (0)", "Documents (3)", "Internal Notes (2)", "History & Audit"]
SR_STRIP_REC = dict(icon="building", name="Sunrise Community Care Pty Ltd", badge="Prospective Supplier", badge_color="purple",
                    meta=[("id", "ABN: 63 987 654 321"), ("phone", "02 8765 4321"), ("mail", "info@sunrisecommunitycare.com.au"), ("pin", "Western Sydney NSW")],
                    right='<div class="rs-rcol"><div class="row">%s Program Interest: <b>Aged Care (SAH)</b></div><div>%s</div></div>' % (
                        ic("home"), status_dot("Status: <b>Assigned</b>")))
SR_SUB = "Sunrise Community Care Pty Ltd &nbsp;•&nbsp; Commercial agreement, capacity and referral partnership"
SR_REC_KEY = key_info([("Record Type:", None, "Supplier Enquiry"), ("Prospect:", None, "Sunrise Community Care Pty Ltd"), ("Program(s):", None, "Aged Care (SAH)"),
                       ("%ss:" % REASON, None, "Service Provision, Pricing, Commercial Agreement, Capacity, Referral Partnership"),
                       ("Assigned To:", None, "Sarah Chen (Procurement)"), ("Next Action:", None, "Confirm meeting with supplier (15 Dec 2026)")])
NS_WF = card("Enquiry Workflow", wf_vertical([("New", "todo"), ("Assigned", "cur"), ("In Progress", "todo"), ("Waiting", "todo"), ("Qualified", "todo"),
                                               ("Converted", "todo"), ("Closed", "todo")]), icon="sitemap", hcls="plain", cls="sub")
NS_REASON_TILES = [("users", "blue", "Service<br>Provision"), ("coins", "yellow", "Pricing /<br>Rates"), ("handshake", "purple", "Commercial<br>Agreement"),
                   ("calendar", "green", "Capacity /<br>Coverage"), ("link", "red", "Referral<br>Partnership")]


def ns_record(title, active, content, overlay="", tabs=None, convert_off=False):
    h1 = "Enquiry Record – ENQ-001358 " + pill("Supplier Enquiry", "purple", cls="lg")
    out = rec_b("Enquiry Record ENQ-001358 — " + title, h1, SR_SUB, rec_strip(SR_STRIP_REC).replace("card rstrip", "card rstrip white"),
                tabs or NS_TABS, active, NS_TARGETS, content, "Convert to Supplier", NS["7.1"], overlay)
    if convert_off:
        out = out.replace(btn("Convert to Supplier", NS["7.1"], "green", icon="user-plus"), btn("Convert to Supplier", None, "off", icon="user-plus"), 1)
    return out


def ns_overview_content():
    tiles = '<div class="rvts">%s</div>' % "".join('<div class="rvt %s">%s<b>%s</b></div>' % (c, ic(i), t) for i, c, t in NS_REASON_TILES)
    summary = card("Enquiry Summary", g("0.9fr 1.3fr", kv([("Enquiry No.", "ENQ-001358"), ("Enquiry Date", ic("calendar") + " 30 Nov 2026"), ("Source", ic("phone") + " Phone"),
                                                          ("Referred By", ic("user") + " Supplier Initiative"), ("Status", pill("Assigned", "blue", cls="wide"))], k="100px", cls="icons"),
                                        '<div class="small">%s<b class="ink">%ss (5)</b>%s</div>' % (
                                            kv([("Enquiry Subject", "Commercial agreement, capacity and referral partnership"),
                                                ("Description", "Discuss a commercial agreement (pricing and terms), confirm service capacity and coverage in Western Sydney, and explore a referral partnership.")], k="100px"),
                                            REASON, tiles)),
                   icon="clipboard", hcls="plain", cls="sub")
    quick = card("Quick Actions", stack(btn("Convert to Supplier", NS["7.1"], "green", icon="building", size="sm").replace('class="btn', 'class="btn block'),
                                        *[btn(t, tg, icon=i, size="sm").replace('class="btn', 'class="btn block') for i, t, tg in [
                                            ("user-plus", "Assign to Team", None), ("calendar", "Schedule Appointment", NS["11"]), ("chat", "Add Interaction", NS["9"]),
                                            ("file", "Add Internal Note", NS["15"]), ("upload", "Upload Document", NS["14"])]]),
                 icon="bolt", hcls="plain", cls="sub")
    verif = card("Contact &amp; Authority Verification", '<div class="vrow">%s</div>' % "".join(
        '<div>%s<span><b>%s</b><small>%s</small></span></div>' % (ic("check-circle", "green"), t, s) for t, s in [
            ("Identity Verified", "ABN &amp; Organisation Check"), ("Contact Verified", "Phone &amp; Email Confirmed"),
            ("Authority to Enquire", "Authorised Representative: Amanda Tran")]), icon="shield", hcls="plain", cls="sub")
    steps = card("Next Steps", "".join('<div class="ns">%s<span>%s</span></div>' % ('<input type="checkbox">', t) for t in [
        "Confirm meeting with supplier (15 Dec 2026)", "Receive indicative pricing and capacity details", "Prepare draft commercial agreement (Module 2)",
        "Convert to supplier (once qualified)"]), icon="flag", hcls="plain", cls="sub")
    recent = card("Recent Interactions (4)", "".join(
        '<div class="ri">%s<div><b>%s</b><p>%s</p></div></div>' % ('<span class="ib soft %s">%s</span>' % (c, ic(i)), t, d) for i, c, t, d in [
            ("phone", "green", "30 Nov 2026, 4:10 pm - Phone Call", "Initial discussion, confirmed interest in commercial agreement."),
            ("mail", "", "30 Nov 2026, 4:05 pm - Email (Outbound)", "Sent supplier information pack and requested pricing and capacity."),
            ("file", "", "30 Nov 2026, 4:00 pm - Document", "Received Supplier Capability Statement."),
            ("plus", "", "30 Nov 2026, 3:58 pm - Enquiry Created", "New supplier enquiry created (ENQ-001358).")]),
                  icon="chat", acts=a("View All →", NS["9"], "lnk small b"), hcls="plain", cls="sub")
    appt = card("Upcoming Appointment (1)", '<div class="row"><b class="ink">%s Supplier Meeting - Commercial &amp; Capacity</b><span class="sp"></span>%s</div>'
                '<div class="kd mt-s">%s 15 Dec 2026 &nbsp; %s 10:00 AM – 11:00 AM<br>%s Microsoft Teams (Online)<br>%s Sunrise Community Care Pty Ltd (Amanda Tran)<br>%s Sarah Chen (Procurement)</div>' % (
                    ic("calendar"), pill("Scheduled", "green"), ic("calendar"), ic("clock"), ic("pin"), ic("building"), ic("user")),
                icon="calendar", acts=a("View All →", NS["11"], "lnk small b"), hcls="plain", cls="sub")
    related = card("Related Records", '<div class="relrow">%s</div>' % "".join('<a href="%s">%s<span><b>%s</b><small>%s</small></span>%s</a>' % (L(tg), ic(i), t, s, ic("chev-r")) for i, t, s, tg in [
        ("users", "Linked Clients &amp; Contacts (0)", "", NS["8"]), ("handshake", "Commercial Agreements (0)", "", NS["12"]),
        ("calendar", "Appointments (1)", "15 Dec 2026 - Scheduled", NS["11"]), ("file", "Documents (3)", "", NS["14"]),
        ("pencil", "Internal Notes (2)", "", NS["15"])]), icon="link", hcls="plain", cls="sub")
    left = g("1.8fr 0.75fr", summary, quick) + '<div class="mt-s"></div>' + verif + '<div class="mt-s"></div>' + g("0.9fr 1.2fr 1.1fr", steps, recent, appt) + \
        '<div class="mt-s"></div>' + related
    return g("minmax(0,1fr) 250px", left, stack(NS_WF, SR_REC_KEY))


def ns_overview():
    return ns_record("Overview", "Overview", ns_overview_content())


SUP_STEPS = [("Supplier Setup", "", NS["7.1"]), ("Review &amp; Verify", "", NS["7.2"]), ("Confirm &amp; Convert", "", NS["7.3"]), ("Completed", "", NS["7.4"])]
SR_WHO = '<span class="av slate sq">%s</span><div><small>Enquiry: <b>ENQ-001358</b></small><br>Sunrise Community Care Pty Ltd</div>' % ic("building")


def hgrid(pairs, cols=2):
    """Label-left form grid: pairs of (label, control, required)."""
    return '<div class="hgrid" style="--n:%d">%s</div>' % (cols, "".join(
        '<label>%s%s</label><div>%s</div>' % (l, ' <span class="req">*</span>' if r else "", c) for l, c, r in pairs))


def chk_list(items, cls=""):
    return '<ul class="chkl %s">%s</ul>' % (cls, "".join("<li>%s<span>%s</span></li>" % (ic("check-circle", "green"), t) for t in items))


def bullets(items, cls=""):
    return '<ul class="bul %s">%s</ul>' % (cls, "".join("<li>%s</li>" % t for t in items))


def kvl(rows, cls=""):
    """Compact bold-label key/value list."""
    return '<dl class="kvl %s">%s</dl>' % (cls, "".join("<dt>%s</dt><dd>%s</dd>" % (k, v) for k, v in rows))


def ns_convert(step):
    onb = pill(ic("clock") + " Onboarding Pending", "yellow", cls="lg")
    sub = "Convert this enquiry to a supplier profile and move to Providers &amp; Suppliers."
    title = "Convert to Supplier"
    if step == 1:
        prof = card("Supplier Profile Setup", hgrid([
            ("Supplier Name", inp("Sunrise Community Care Pty Ltd"), True), ("Trading Name", inp("Sunrise Community Care"), False),
            ("ABN", inp("63 987 654 321"), True), ("Supplier Category", sel_("Service Provider"), True),
            ("Program Interest", sel_("Aged Care (SAH)"), True), ("Coverage Region", sel_("Western Sydney NSW"), True),
            ("Supplier Status<br>(After Conversion)", sel_("Active Pending Approval"), True), ("Assigned Team", sel_("Procurement"), True),
            ("Account Owner", sel_("Sarah Chen", icon="user"), True)]), icon="file", hcls="plain", cls="sub")
        comm = card("Commercial &amp; Service Setup",
                    '<div class="hgrid" style="--n:1"><label>Primary Services Offered <span class="req">*</span></label><div class="row" style="gap:22px">%s</div></div>' % "".join(
                        cbx(t, True) for t in ["Personal Care", "Domestic Assistance", "Allied Health Support"]) +
                    hgrid([("Referral Partnership", sel_("Enabled"), True), ("Capacity Updates", sel_("Required"), True),
                           ("Preferred Engagement Model", sel_("Commercial Agreement"), True), ("Accepting New Referrals", sel_("Yes"), True)]) +
                    '<div class="row mt-s" style="gap:90px">%s%s</div>' % (cbx("Onboarding Task List " + ic("info"), True), cbx("Draft Commercial Agreement " + ic("info"), True)),
                    icon="handshake", hcls="plain", cls="sub")
        notes = card("Setup Notes", ta("Initial supplier profile will be created from the enquiry. Commercial agreement, service pricing and capacity details can be finalised after conversion."),
                     icon="chat", hcls="plain", cls="sub")
        carry = card("Information to be Carried Forward", chk_list([
            "<b>Enquiry Details</b> - commercial agreement, capacity and referral partnership", "<b>Linked Clients &amp; Contacts</b> - 0 linked clients / contacts",
            "<b>Interactions</b> - 4 records", "<b>Linked Enquiries</b> - 0", "<b>Appointments</b> - 1 scheduled appointment", "<b>Documents</b> - 3 files",
            "<b>Internal Notes</b> - 2 notes", "<b>History &amp; Audit</b> - complete audit trail retained"]), icon="file", hcls="plain", cls="sub")
        guide = card("Conversion Guidance", bullets(["Converting creates the supplier master profile.", "It does not automatically approve pricing or sign agreements.",
                                                     "Supplier can be activated for downstream management after onboarding review."]), icon="info", hcls="plain", cls="sub")
        body = g("1.75fr 1fr", stack(prof, comm, notes), stack(carry, guide))
        footer = btn("Cancel", NS["7"], size="lg") + btn("Save as Draft", None, size="lg") + btn("Next: Review &amp; Verify", NS["7.2"], "primary", size="lg")
        who, close = SR_WHO, NS["7"]
    elif step == 2:
        checks = [("Organisation profile and contact details", "Completed"), ("ABN and organisation identity verification", "Verified"),
                  ("Primary contact person confirmed", "Verified"), ("Service categories / supplier type confirmed", "Completed"),
                  ("Service area and capacity details captured", "Completed"), ("Pricing / indicative rate information reviewed", "Reviewed"),
                  ("Referral partnership interest confirmed", "Confirmed"), ("Compliance and supporting documents reviewed", "Reviewed"),
                  ("Duplicate supplier check", "No Duplicate Found")]
        ready = card("Supplier Conversion Readiness", table(["Check Item", "Status"], [[t, '<span class="row">%s%s</span>' % (ic("check-circle", "green"), pill(st, "green"))] for t, st in checks],
                                                            "v2t compact tight"), icon="file", hcls="plain", cls="sub")
        review = card("Supplier Profile Review", g("1fr 1fr", kvl([
            ("Supplier name:", "Sunrise Community Care Pty Ltd"), ("Supplier ID (new):", "Auto-generate (e.g. SUP-001482)"), ("Supplier type:", "Service Provider"),
            ("Program interest:", "Aged Care (SAH)"), ("Categories:", "Service Provision, Pricing / Rates, Commercial Agreement, Capacity / Coverage, Referral Partnership")]),
            kvl([("Service area:", "Western Sydney NSW"), ("Primary contact:", "Amanda Tran"), ("Assigned team:", "Procurement"), ("Assigned manager:", "Sarah Chen"),
                 ("Supplier status after conversion:", pill("Onboarding Pending", "blue"))])), icon="users", hcls="plain", cls="sub")
        comm = card("Commercial &amp; Operational Summary", kvl([
            ("Commercial agreement:", "To be created after conversion"), ("Indicative pricing:", "Received for review"), ("Capacity / coverage:", "Western Sydney coverage confirmed"),
            ("Referral partnership:", "Interested / under discussion"), ("Next onboarding task:", "Prepare supplier onboarding and agreement setup")], "wide"), icon="layers", hcls="plain", cls="sub")
        carry = card("Information to be Carried Forward", chk_list([
            "Supplier profile information", "Contact persons (2)", "Worker / representative records (1)", "Linked clients &amp; contacts (1)", "Interactions (4)",
            "Appointments (1)", "Documents (3)", "Internal notes (2)", "History &amp; Audit"], "tight"), icon="file", hcls="plain", cls="sub")
        notes = card("Review Notes", bullets(["All required supplier setup information has been reviewed.", "No duplicate supplier record found.",
                                              "Conversion will create a supplier profile and move the record to Supplier Management.",
                                              "Commercial agreements and invoice setup can continue after conversion."]), icon="info", hcls="plain", cls="sub")
        go = callout("Ready to Proceed", "All mandatory review items are complete. Continue to Confirm &amp; Convert.", "ok", "check")
        body = '<p class="small ink" style="margin:0 0 6px">Step 2 of 4 - Review &amp; Verify</p>' + g("1.45fr 1fr", stack(ready, review, comm), stack(carry, notes, go))
        footer = btn("Cancel", NS["7"], size="lg") + btn("Back to Supplier Setup", NS["7.1"], size="lg") + btn("Next: Confirm &amp; Convert", NS["7.3"], "primary", size="lg")
        who, close = SR_WHO, NS["7"]
    else:
        title, sub, who, close = "Confirm &amp; Convert to Supplier", "Review the details below and confirm to convert this enquiry to a supplier.", None, NS["7"]
        if step == 3:
            summ = card("Conversion Summary", kvl([
                ("Action:", "Convert to Supplier"), ("Organisation:", "Sunrise Community Care Pty Ltd"), ("ABN:", "63 987 654 321"), ("Program(s):", "Aged Care (SAH)"),
                ("Supplier Type:", "Service Provider"), ("Service Area:", "Western Sydney NSW"), ("Primary Contact:", "Melissa Tran"), ("Enquiry No.:", "ENQ-001358"),
                ("New Supplier Status:", onb)], "mid"), icon="file", hcls="plain", cls="sub")
            what = card("What Will Be Created / Updated", chk_list([
                "Create supplier profile in Providers &amp; Suppliers", "Set supplier status to Onboarding Pending", "Link existing contacts (2)",
                "Retain all linked records (interactions, appointments, documents, internal notes, history &amp; audit)", "Enable Commercial Agreement setup (Module 2)",
                "Make supplier available for service planning and future invoicing (after onboarding)"]), icon="layers", hcls="plain", cls="sub")
            conf = card("Confirmation", cbx("I have reviewed and verified the supplier information. I confirm the conversion is accurate and ready to proceed.", True),
                        icon="info", hcls="plain", cls="sub soft")
            body = g("1fr 1fr", summ, what) + '<div class="mt"></div>' + conf
            footer = btn("Cancel", NS["7"], size="lg") + btn("Back to Review &amp; Verify", NS["7.2"], size="lg", icon="chev-l") + \
                btn("Confirm and Convert", NS["7.4"], "green", size="lg", icon="check-circle")
        else:
            okb = '<div class="okbanner">%s<div><h2>Supplier Created Successfully</h2><p>This enquiry has been converted to a supplier record and is ready for onboarding.</p></div></div>' % (
                '<span class="ib green lg">%s</span>' % ic("check"))
            res = card("Conversion Result", kvl([("Supplier Name:", "Sunrise Community Care Pty Ltd"), ("Supplier ID:", "SUP-000128"), ("ABN:", "63 987 654 321"),
                                                 ("Supplier Type:", "Service Provider"), ("Service Area:", "Western Sydney NSW"), ("New Supplier Status:", onb)], "mid"),
                       icon="file", hcls="plain", cls="sub")
            carry = card("Records Carried Forward", chk_list(["Linked contacts (2)", "Appointments (1)", "Interactions (1)", "Documents (3)", "Internal notes (2)",
                                                              "History &amp; audit (full record)", "Enable commercial agreements (Module 2)"], "tight"), icon="layers", hcls="plain", cls="sub")
            nxt = card("Next Recommended Actions", bullets(["Complete supplier onboarding.", "Confirm capacity and coverage.", "Prepare commercial agreement.",
                                                            "Review fees and invoicing setup."], "two"), icon="target", hcls="plain", cls="sub soft")
            body = okb + g("1fr 1fr", res, carry) + '<div class="mt"></div>' + nxt
            footer = btn("Close", NS["7"], size="lg") + btn("Back to Enquiry Record", NS["7"], size="lg", icon="chev-l") + \
                btn("Go to Supplier Record", None, "green", size="lg", icon="ext")
    inner = conv_chrome(title, sub, who, "Prospective Supplier", SUP_STEPS, step, None, "", "", body, footer, close, done_all=(step == 4), icon="calendar", ticks=True)
    width = "min(1120px, 86vw)" if step < 3 else "min(920px, 74vw)"
    return ns_record("Convert to Supplier — step %d" % step, "Overview", ns_overview_content(), overlay(inner, "modal", width))


TAB_ICONS.update({"Linked People": "users"})
NS_TARGETS["Linked People"] = NS["8.5"]
SR_LINK_KEY = [("Record Type:", None, "Supplier Enquiry"), ("Supplier:", None, "Sunrise Community Care Pty Ltd"), ("Program(s):", None, "Aged Care (SAH)"),
               ("%ss:" % REASON, None, "Service Provision, Pricing, Commercial Agreement, Capacity, Referral Partnership"),
               ("Assigned To:", None, "Sarah Chen (Procurement)"), ("Next Action:", None, "Confirm meeting with supplier (15 Dec 2026)")]
NS_LINK_QUICK = [("link", "Link Existing Client", NS["8.3"]), ("user-plus", "Add Supplier Contact", NS["8.1"]), ("calendar", "Schedule Appointment", NS["11"]),
                 ("chat", "Add Interaction", NS["9"]), ("upload", "Upload Document", NS["14"])]


def dots_btn():
    return '<a class="ib soft" href="#">%s</a>' % ic("more")


def ns_linked_content():
    empty = '<div class="empty3">%s<b>No linked clients yet</b><p>Link an existing client, family member or related record if relevant to this enquiry.</p><div class="row" style="justify-content:center;gap:18px">%s<a class="lnk" href="#">%s Search possible matches</a></div></div>' % (
        ic("users"), btn("Link Existing Client", NS["8.3"], "primary", icon="plus", size="sm"), ic("search"))
    clients = card(None, tab_head("users", "Linked Clients (0)", "Clients associated with this supplier (e.g. service provision, referral or program delivery).",
                                  btn("Link Existing Client", NS["8.3"], icon="link", size="sm") + btn("Create Related Record", NS["8.1"], icon="plus", size="sm")) +
                   mini_stats([("users", "blue", "0", "Total Linked Clients"), ("sitemap", "blue", "0", "Family Relationships"), ("user", "blue", "0", "Representatives"),
                               ("search", "blue", "0", "Existing Client Matches")]) +
                   '<div class="card mt-s"><div class="ihead six"><span>Client ID</span><span>Client Name</span><span>Relationship</span><span>Program</span><span>Status</span><span>Linked By</span><span>Actions</span></div>%s</div>' % empty)
    row = ["1", '<span class="row">%s<b>Melissa Tran</b></span>' % av("MT", "purple"), "Supplier<br>Representative",
           '<div class="kd">%s 0419 775 240<br>%s melissa.tran@sunrisecommunitycare.com.au</div>' % (ic("phone"), ic("mail")),
           '<input type="radio" checked>', '<span class="row">%s<span>Yes<br>(Supplier)</span></span>' % ic("check-circle", "green"), pill("Active", "green", cls="lg"),
           '<span class="row">%s%s</span>' % ('<a class="ib soft" href="#">%s</a>' % ic("eye"), dots_btn())]
    contacts = card(None, tab_head("users", "Supplier Contacts (1)", "Key contacts from the supplier for enquiries, agreements and operational matters.",
                                   btn("Add Contact", NS["8.1"], icon="plus", size="sm")) +
                    table(["#", "Contact Name", "Role / Position", "Contact Details", "Primary", "Authority to Enquire", "Status", "Actions"], [row], "v2t compact"))
    guide = callout("Linking Guidance", '<ul><li>Link clients only where there is a clear service, referral or commercial relationship.</li>'
                    '<li>Supplier contacts are people from the supplier (e.g. director, operations, accounts, authorised representative).</li>'
                    '<li>A supplier contact is not automatically a client.</li><li>Maintain identity and authority verification records before linking.</li></ul>')
    left = clients + '<div class="mt-s"></div>' + contacts + '<div class="mt-s"></div>' + guide
    return g("minmax(0,1fr) 250px", left, stack(quick_list(NS_LINK_QUICK), key_info(SR_LINK_KEY, "Linked Clients &amp; Contacts Guidance")))


NS_TABS_LINK1 = ["Overview", "Linked Clients & Contacts (1)"] + NS_TABS[2:]


def ns_linked_clients():
    return ns_record("Linked Clients & Contacts", "Linked Clients & Contacts", ns_linked_content(), tabs=NS_TABS_LINK1, convert_off=True)


def nsec(n, icon, title, sub, body):
    return '<div class="nsec"><div class="nsec-h"><i>%s</i>%s<b>%s</b><small>%s</small></div>%s</div>' % (n, ic(icon) if icon else "", title, sub, body)


def lock_inp(value):
    return '<div class="inp ro lockinp">%s<span style="flex:1">%s</span>%s</div>' % (ic("building"), value, ic("lock"))


LOCK_NOTE = '<div class="locknote">%s Locked: inherits from this enquiry (Supplier: Sunrise Community Care Pty Ltd).</div>' % ic("info")
REL_KINDS = [("Contact Person", "A contact for a supplier or business<br>(e.g. account manager, operations, billing).", "user", NS["8.1"]),
             ("Worker", "A worker for service delivery<br>(e.g. support worker, nurse, AIN).", "briefcase", NS["8.2"]),
             ("Linked Client", "A client connected to this supplier enquiry (e.g. person being referred, considering for services).", "users", NS["8.3"])]


def rel_modal(kind, sections, created, notes, create_target):
    cats = '<div class="rkinds">%s</div>' % "".join('<a class="rk %s" href="%s">%s<div><b>%s</b><small>%s</small></div><span class="rk-rd">%s</span></a>' % (
        "on" if t == kind else "", L(tg), ic(i), t, s_, ic("check") if t == kind else "") for t, s_, i, tg in REL_KINDS)
    left = nsec("1", None, "Record Category", "Select the type of related record to add.", cats) + "".join(sections)
    right = stack(card("What will be created<br>(%s)" % kind, '<dl class="wwc">%s</dl>' % "".join(
        '<dt>%s%s</dt><dd>%s</dd>' % (ic(i), k, v) for i, k, v in created), icon="clipboard", hcls="plain", cls="sub soft"),
        card("Process Notes", '<ul class="pnotes">%s</ul>' % "".join("<li>%s<span>%s</span></li>" % (ic("check"), t) for t in notes), icon="info", hcls="plain", cls="sub soft"))
    body = '<div class="g" style="--cols:minmax(0,1fr) 230px"><div>%s</div>%s</div>' % (left, right)
    inner = ov_head("user-plus", "Create Related Record", "Add a related record to this supplier enquiry when the person or client does not already exist in the system.", NS["8"]) + \
        '<div class="ovb">%s</div><div class="ovf">%s%s%s</div>' % (body, btn("Cancel", NS["8"], size="lg"), btn("Save as Draft", None, size="lg", icon="save"),
                                                               btn("Create Related Record", create_target, "primary", size="lg", icon="plus"))
    return ns_record("Create Related Record — " + kind, "Linked Clients & Contacts", ns_linked_content(), overlay(inner, "modal", "min(1020px, 82vw)"),
                     tabs=NS_TABS_LINK1, convert_off=True)


def name_row():
    return [fld("Title", sel_("Mr"), req=True), fld("First Name", inp("", "Enter first name"), req=True), fld("Last Name", inp("", "Enter last name"), req=True),
            fld("Preferred Name", inp("", "e.g. Jack"))]


def ns_rel_contact():
    secs = [
        nsec("2", "user", "Contact Person Details", "Enter the contact person's personal and work details.",
             form(name_row(), "0.8fr 1fr 1fr 1fr") + form([fld("Role / Position", sel_("Select role / position", ph=True), req=True), fld("Department", sel_("Select department", ph=True))], "1fr 1fr")),
        nsec("3", "building", "Organisation &amp; Contact Information", "Link this contact to the supplier organisation and capture their contact details.",
             form([fld("Supplier / Organisation", lock_inp("Sunrise Community Care Pty Ltd"), req=True), fld("Primary Contact", sel_("Yes"), req=True)], "1.4fr 1fr") + LOCK_NOTE +
             form([fld("Phone (Direct)", inp("", "e.g. 02 8765 4321", icon="phone")), fld("Mobile", inp("", "e.g. 0418 765 309", icon="phone")),
                   fld("Email", inp("", "e.g. name@sunrisecommunitycare.com.au", icon="mail"), req=True)], "1fr 1fr 1.4fr")),
        nsec("4", "link", "Relationship &amp; Access", "Define the contact's relationship to this enquiry and their authority.",
             form([fld("Relationship to Enquiry", sel_("Select relationship", ph=True) + '<small class="hint">(e.g. enquiry owner, decision maker, referrer)</small>', req=True),
                   fld("Authority / Decision Role", sel_("Select authority", ph=True) + '<small class="hint">(e.g. authorised contact, decision maker, billing contact)</small>', req=True)], "1fr 1fr") +
             '<b class="small ink">Contact Responsibilities (select all that apply)</b><div class="row" style="gap:22px;margin-top:4px">%s</div>' % "".join(
                 cbx(t) for t in ["Service coordination", "Commercial / contract", "Billing / finance", "Operations", "Other"])),
        nsec("5", "shield", "Consent &amp; Communication", "Confirm permission to store and use the contact's details.",
             '<div class="g" style="--cols:1fr 170px"><div class="stack" style="--g:4px">%s%s</div>%s</div>' % (
                 cbx('Contact consents to their details being stored and used for this supplier enquiry. <span class="req">*</span>', True),
                 cbx("Allow this contact to receive enquiry updates and communications."), fld("Consent Date", inp("", "dd/mm/yyyy", icon_r="calendar"), req=True))),
        nsec("6", "file", "Notes / Purpose", "Add any relevant notes about this contact (e.g. how they were identified, purpose of contact).",
             ta("", "e.g. Primary contact for commercial agreement and service coordination.", count="0 / 500", h="52px"))]
    created = [("file", "Record Type:", "Contact Person"), ("building", "Linked to Supplier:", "Sunrise Community Care Pty Ltd"), ("user", "Role / Position:", "e.g. Account Manager"),
               ("users", "Primary Contact:", "Yes / No"), ("shield", "Authority:", "e.g. Authorised Contact"), ("check-circle", "Status on Save:", pill("Active", "green"))]
    notes = ["Use this record type for a contact person from a supplier or business.", "Capture their role, authority and contact details.",
             "Link to the supplier organisation (e.g. Sunrise Community Care Pty Ltd).", "Consent is required before saving."]
    return rel_modal("Contact Person", secs, created, notes, NS["8.5"])


def ns_rel_worker():
    secs = [
        nsec("2", None, "Worker Details", "Enter the worker's personal and employment details.",
             form(name_row(), "0.8fr 1fr 1fr 1fr") + form([fld("Role / Position", sel_("Select role / position", ph=True), req=True), fld("Worker Type", sel_("Select worker type", ph=True), req=True)], "1fr 1fr") +
             form([fld("Employment Status", sel_("Select employment status", ph=True), req=True), fld("Employment Start Date", inp("", "dd/mm/yyyy", icon_r="calendar")),
                   fld("Employment End Date (if applicable)", inp("", "dd/mm/yyyy", icon_r="calendar"))], "1.2fr 1fr 1fr")),
        nsec("3", None, "Organisation &amp; Employment", "Link this worker to the supplier organisation and capture employment details.",
             form([fld("Supplier / Organisation", lock_inp("Sunrise Community Care Pty Ltd"), req=True), fld("Primary Worker for Enquiry", sel_("Yes"), req=True)], "1.4fr 1fr") + LOCK_NOTE +
             form([fld("Work Location / Service Area", sel_("Select location / service area", ph=True)), fld("Program / Service Involvement", sel_("Select program / service", ph=True))], "1fr 1fr")),
        nsec("4", None, "Qualifications &amp; Compliance", "Capture the worker's relevant qualifications, checks and clearances.",
             '<div class="g" style="--cols:1fr 1.2fr 150px"><div><b class="small ink">Qualifications (select all that apply)</b><div class="g" style="--cols:1fr 1fr;gap:2px 10px">%s</div></div>'
             '<div><b class="small ink">Mandatory Checks / Clearances</b>%s</div>%s</div>' % (
                 "".join(cbx(t) for t in ["Certificate III", "Degree", "Diploma", "Other"]),
                 '<div class="stack" style="--g:2px">%s</div>' % "".join(cbx(t) for t in ["Police Check", "Working with Children Check", "NDIS Worker Check", "Other"]),
                 fld("Expiry Date (if applicable)", inp("", "dd/mm/yyyy", icon_r="calendar")))),
        nsec("5", None, "Worker Consent &amp; Communication", "Confirm permission to store and use the worker's details.",
             '<div class="g" style="--cols:1fr 170px"><div class="stack" style="--g:4px">%s%s</div>%s</div>' % (
                 cbx('Worker consents to their details being stored and used for this supplier enquiry. <span class="req">*</span>', True),
                 cbx("Allow the worker to receive enquiry updates and communications."), fld("Consent Date", inp("", "dd/mm/yyyy", icon_r="calendar"), req=True))),
        nsec("6", None, "Notes / Purpose", "Add any relevant notes about this worker (e.g. skills, availability, service interest).",
             ta("", "e.g. Available for aged care services, experienced in personal care and community support.", count="0 / 500", h="52px"))]
    created = [("file", "Record Type:", "Worker"), ("building", "Linked to Supplier:", "Sunrise Community Care Pty Ltd"), ("user", "Role / Position:", "e.g. Support Worker"),
               ("users", "Worker Type:", "e.g. Support Worker"), ("briefcase", "Employment:", "e.g. Permanent"), ("star", "Primary Worker:", "Yes / No"),
               ("check-circle", "Status on Save:", pill("Active", "green"))]
    notes = ["Use this record type for a worker who provides services on behalf of the supplier.", "Capture worker role, employment, qualifications and mandatory checks.",
             "Link to the supplier organisation (e.g. Sunrise Community Care Pty Ltd).", "Consent is required before saving."]
    return rel_modal("Worker", secs, created, notes, NS["8.4"])


def ns_rel_client():
    match = ('<div class="matchbox"><div class="mb-h">%s Match Found – Existing Client</div><div class="row">%s<div style="flex:1"><b class="ink">Jordan Lee</b>'
             '<div class="row small" style="gap:18px"><span>DOB: 14 Mar 1948 (78 yrs)</span><span>Client ID: CL-000458</span><span>Program: SAH (Support at Home)</span></div>'
             '%s</div>%s</div></div>') % (ic("check-circle", "green"), av("JL", "lg slate"), pill("Status: Active", "green"), btn("Link this Client", None, icon="link", size="sm"))
    secs = [
        nsec("2", None, "Find Existing Record", "Search for an existing client first to avoid duplication.",
             '<div class="row">%s%s</div>' % ('<div style="flex:1">%s</div>' % inp("", "Search client by name, date of birth, client ID, NDIS number, or mobile...", icon="search"),
                                               btn("Search", None, "primary", icon="plus")) + match +
             '<div class="ordiv"><span>OR</span></div><div class="newbox">%s<div><b>Create New Linked Client</b><small>No matching client found? Create a new client record and link it to this enquiry.</small></div></div>' % ic("plus")),
        nsec("3", None, "Client Profile – New Client", "",
             form(name_row(), "0.8fr 1fr 1fr 1fr") +
             form([fld("Date of Birth", inp("", "dd/mm/yyyy", icon_r="calendar"), req=True), fld("Gender", sel_("Select"), req=True), fld("Mobile", inp("", "e.g. 0418 765 309")),
                   fld("Email", inp("", "e.g. name@email.com"))], "1fr 0.8fr 1fr 1fr") +
             form([fld("Address", inp("", "e.g. 12/45 Harbour Rd")), fld("Suburb", sel_("Select suburb", ph=True)), fld("State", sel_("NSW")), fld("Postcode", inp("", "e.g. 2060"))],
                  "1.6fr 1fr 0.6fr 0.7fr")),
        nsec("4", None, "Program &amp; Service Interest", "",
             form([fld("Program Interest", sel_("Select program", ph=True), req=True), fld("Service Interest / Support Type", sel_("Select service type", ph=True), req=True),
                   fld("Urgency", sel_("Select", ph=True), req=True)], "1fr 1fr 1fr") +
             form([fld("Referral Source", sel_("Select referral source", ph=True)), fld("Referral / Discussion Notes", inp("", "e.g. home care support following hospital discharge"))], "1fr 2fr")),
        nsec("5", None, "Relationship &amp; Consent", "",
             form([fld("Relationship to Supplier Enquiry", sel_("Select relationship", ph=True), req=True), fld("Consent Status", sel_("Select", ph=True), req=True),
                   fld("Consent Date", inp("", "dd/mm/yyyy", icon_r="calendar"))], "1fr 1fr 1fr")),
        nsec("6", None, "Notes / Purpose", "",
             ta("", "Add any additional context, purpose or relevant notes for linking this client to the enquiry...", count="0 / 500", h="44px"))]
    created = [("file", "Record Type:", "Linked Client"), ("building", "Linked to Supplier:", "Sunrise Community Care Pty Ltd"), ("clipboard", "Linked to Enquiry:", "ENQ-001358"),
               ("heart", "Relationship:", "e.g. Referral / Service Interest"), ("home", "Program Interest:", "Aged Care (SAH)"),
               ("check-circle", "Status on Save:", pill("Active Link Pending", "green"))]
    notes = ["Search for an existing client first.", "Link the existing client, or create a new client if not found.",
             "Capture program, service interest, relationship and consent.", "The linked client will be visible in the Linked Clients tab of this enquiry."]
    return rel_modal("Linked Client", secs, created, notes, NS["8.5"])


def ns_rel_done():
    box = '<div class="sgrid">%s</div>' % "".join('<div>%s<span><small>%s</small><b>%s</b></span></div>' % (ic(i), k, v) for i, k, v in [
        ("user", "Worker", "Jordan Lee"), ("clipboard", "Worker ID", "WK-001276"), ("briefcase", "Role / Position", "Support Worker"),
        ("sitemap", "Engagement Type", "Supplier-Employed Worker"), ("building", "Supplier", "Sunrise Community Care Pty Ltd"),
        ("check-circle", "Status", pill(ic("clock") + " Onboarding Pending", "yellow", cls="lg"))])
    nxt = callout("Next Steps", '<ul><li>Complete onboarding (e.g. required documents, qualifications and compliance checks).</li>'
                  '<li>The worker will not be available for rostering, payroll or service delivery until onboarding is completed and the status is changed to Active.</li></ul>')
    inner = ov_head("user-plus", "Create Related Record", "Add a related record to this supplier enquiry when the person or client does not already exist in the system.", NS["8.5"]) + \
        '<div class="ovb"><div class="succ">%s<h2>Worker Record Created Successfully</h2><p>A new worker record has been created and linked to this supplier enquiry.</p></div>%s%s</div>' % (
            '<span class="succ-ic">%s</span>' % ic("check"), box, nxt) + \
        '<div class="ovf">%s<span class="sp"></span>%s%s</div>' % (btn("Close", NS["8.5"], size="lg"), btn("View Worker Record", None, size="lg", icon="ext"),
                                                                    btn("Create Another Related Record", NS["8.1"], "primary", size="lg", icon="plus"))
    return ns_record("Worker Record Created", "Linked Clients & Contacts", ns_linked_content(), overlay(inner, "modal", "min(700px, 60vw)"),
                     tabs=NS_TABS_LINK1, convert_off=True)


def ns_linked_people():
    clients = card(None, tab_head("users", "Linked Clients (0)", "Clients associated with this supplier enquiry (e.g. person being referred, considering for services).") +
                   '<div class="row between">%s<div class="row">%s%s</div></div>' % (
                       mini_stats([("users", "blue", "0", "Total Linked Clients")]), btn("Link Existing Client", NS["8.3"], icon="plus", size="sm"),
                       btn("Create Linked Client", NS["8.3"], icon="plus", size="sm")) +
                   '<div class="card mt-s"><div class="ihead six"><span>Client ID</span><span>Client Name</span><span>Date of Birth</span><span>Program Interest</span><span>Relationship</span><span>Link Status</span><span>Actions</span></div>'
                   '<div class="empty3">%s<b>No clients linked yet</b><p>Link an existing client or create a new client to associate with this enquiry.</p></div></div>' % ic("users"))
    contacts = card(None, tab_head("users", "Supplier Contacts (1)", "Key contacts from the supplier organisation (e.g. account manager, operations contact).",
                                   btn("Add Supplier Contact", NS["8.1"], icon="plus", size="sm")) +
                    table(["#", "Contact Name", "Role / Position", "Email", "Mobile", "Primary Contact", "Actions"],
                          [["1", '<span class="row">%s<b>Melissa Tran</b></span>' % av("MT", "purple"), "Account Manager", "melissa.tran@sunrisecommunitycare.com.au", "0418 765 309",
                            pill("Yes", "green", cls="lg"), dots_btn()]], "v2t compact"))
    workers = card(None, tab_head("briefcase", "Linked Workers (1)", "Workers from this supplier who are relevant to the enquiry (e.g. support worker, nurse, therapist).",
                                  btn("Add Worker", NS["8.2"], icon="plus", size="sm")) +
                   table(["#", "Worker ID", "Worker Name", "Role / Position", "Engagement Type", "Status", "Actions"],
                         [["1", "WK-001932", "<b>Alex Morgan</b>", "Support Worker", "Supplier-Employed Worker", pill(ic("clock") + " Onboarding Pending", "yellow", cls="lg"), dots_btn()]],
                         "v2t compact"))
    guide = callout("Linkage Guidance", '<ul><li>Link clients only where there is a clear and relevant connection to this supplier enquiry (e.g. referral, service consideration, capacity planning).</li>'
                    '<li>Supplier contacts are people from the supplier organisation (e.g. account manager, operations lead).</li>'
                    '<li>Link workers where relevant to this enquiry (e.g. named support worker, service delivery consideration).</li>'
                    '<li>Maintain identity and authority information (e.g. primary contact, decision maker, consent) when linking records.</li></ul>')
    left = clients + '<div class="mt-s"></div>' + contacts + '<div class="mt-s"></div>' + workers + '<div class="mt-s"></div>' + guide
    content = g("minmax(0,1fr) 250px", left, stack(quick_list(NS_LINK_QUICK), key_info(SR_LINK_KEY, "Linked People Guidance")))
    tabs = ["Overview", "Linked People (2)"] + NS_TABS[2:]
    return ns_record("Linked People", "Linked People", content, tabs=tabs, convert_off=True)


# ---------------------------------------------------------------------------
# New Supplier — record tabs 9–16 (one shared layout: list card, summary + quick actions, guidance)
# ---------------------------------------------------------------------------
def fbar(search_ph, filters):
    """Search box, labelled filter selects (label, value, icon_r) and a Clear Filters link."""
    cells = "".join(fld(l, inp(v, icon_r="calendar") if cal else sel_(v)) for l, v, cal in filters)
    return '<div class="fbar2" style="--n:%d"><div class="fb-s">%s</div>%s<a class="lnk small b" href="#">Clear Filters</a></div>' % (
        len(filters), inp("", search_ph, icon="search"), cells)


def pager2(text):
    return ('<div class="pager2"><span>%s</span><span class="sp"></span><span class="row small">Rows per page: %s</span>'
            '<div class="pages"><span>«</span><span>%s</span><span class="on">1</span><span>%s</span><span>»</span></div></div>') % (
        text, sel_("10", w="70px"), ic("chev-l"), ic("chev-r"))


def empty4(icon, title, text, btns):
    return '<div class="empty4"><span class="e4-ic">%s</span><b>%s</b><p>%s</p><div class="e4-b">%s</div></div>' % (ic(icon), title, text, "".join(btns))


def ns_tab(title, active, head, body, summary, quick, guide_title, guide_items):
    guide = callout(guide_title, "<ul>%s</ul>" % "".join("<li>%s</li>" % t for t in guide_items), "wide")
    content = g("minmax(0,1fr) 250px", card(None, head + body, cls="tabcard"), stack(summary, quick_list(quick))) + '<div class="mt-s"></div>' + guide
    return ns_record(title, active, content)


def who2(icon, *names):
    return '<span class="row top">%s<span>%s</span></span>' % (ic(icon, "blue2"), "<br>".join(names))


def subj(title, text):
    return '<b class="ink">%s</b><div class="small">%s</div>' % (title, text)


SC_JP = ("Sarah Chen (ATS)", "James Parker (Sunrise)")


def ns_interactions():
    rows = [["15 Dec 2026<br><small>Tue, 10:30 AM</small>", pill(ic("users") + " Meeting", "purple", cls="lg"),
             subj("Initial supplier discussion", "Introduced our service model, program needs (Aged Care – SAH) and supplier requirements. Sunrise confirmed interest and capacity to support."),
             who2("users", *SC_JP), pill(ic("check-circle") + " Completed", "green", cls="lg"), "Send information pack by 16 Dec 2026", dots_btn()],
            ["10 Dec 2026<br><small>Thu, 2:15 PM</small>", pill(ic("phone") + " Phone Call", "blue", cls="lg"),
             subj("Follow up on interest", "Confirmed receipt of enquiry and discussed potential service scope and next steps."),
             who2("phone", *SC_JP), pill(ic("chat") + " Discussed", "blue", cls="lg"), "Schedule supplier meeting", dots_btn()],
            ["08 Dec 2026<br><small>Tue, 11:00 AM</small>", pill(ic("mail") + " Email", "blue", cls="lg"),
             subj("Information request", "Sent supplier information pack, including service requirements, commercial arrangements and onboarding process."),
             who2("mail", *SC_JP), pill(ic("send") + " Sent", "purple", cls="lg"), "Awaiting supplier response", dots_btn()],
            ["05 Dec 2026<br><small>Fri, 3:20 PM</small>", pill(ic("mail") + " Email", "blue", cls="lg"),
             subj("Enquiry received", "Initial enquiry from Sunrise Community Care Pty Ltd to become a service supplier for Aged Care (SAH)."),
             who2("mail", "James Parker (Sunrise)"), pill(ic("folder") + " Received", "gray", cls="lg"), "Review and contact supplier", dots_btn()]]
    body = fbar("Search interactions by subject, note or participant...", [("Interaction Type", "All Types", 0), ("Outcome", "All Outcomes", 0), ("Date Range", "All Dates", 1)]) + \
        table(["Date &amp; Time ↓", "Interaction Type", "Subject", "Participants", "Outcome", "Next Action", "Actions"], rows, "v2t compact") + pager2("Showing 1 – 4 of 4 interactions")
    summary = card("Interaction Summary", '<div class="isum2">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in [
        ("calendar", "Last Contact", "28 Nov 2026, 10:20am"), ("phone", "Preferred Contact Method", "Email (accounts@abccare.com.au)"),
        ("calendar", "Next Follow-up Due", "<b>02 Dec 2026</b>")]), icon="bars", hcls="plain", cls="sub")
    head = tab_head("chat", "Interactions (4)", "All communications, meetings and activities related to this supplier enquiry.",
                    btn("Add Interaction", None, "primary", icon="plus", size="sm"))
    return ns_tab("Interactions", "Interactions", head, body, summary,
                  [("plus", "Add Interaction", None), ("mail", "Send Email", None), ("phone", "Log Phone Call", None), ("clipboard", "Create Follow-up Task", None)],
                  "Interaction Guidance", ["Record all communications, meetings and key activities with the supplier (e.g. calls, emails, meetings, document requests).",
                                           "Keep a clear record of the discussion, outcome and any agreed next actions with due dates.",
                                           "Use consistent and concise subject lines and notes to support history and audit.",
                                           "Link relevant people (e.g. supplier contacts, internal staff) as participants for each interaction."])


def head_table(headers, inner, check=False):
    """A table header row over custom content (an empty state)."""
    return table(headers, [], "v2t compact") + inner


def ns_linked_enquiries():
    body = fbar("Search linked enquiries by enquiry no., title or subject...", [("Link Type", "All Link Types", 0), ("Program", "All Programs", 0), ("Status", "All Statuses", 0)]) + \
        head_table(["Enquiry No.", "Enquiry Title", "Link Type", "Program", "Status", "Created Date", "Created By", "Actions"],
                   empty4("link", "No Linked Enquiries", "There are no related enquiries linked to this enquiry yet.",
                          [btn("Link an Existing Enquiry", None, "primary", icon="link"), btn("Create a Related Enquiry", NEWENQ, icon="plus")]))
    head = tab_head("link", "Linked Enquiries (0)", "Other enquiries that are related to this enquiry (e.g. same supplier, linked program, referral or follow-up).",
                    btn("Link Enquiry", None, "primary", icon="plus", size="sm"))
    summary = side_summary("Linked Enquiries Summary", [("Total Linked Enquiries", "0"), ("Same Supplier", "0"), ("Same Program", "0"), ("Referral / Related", "0"), ("Follow-up", "0")])
    return ns_tab("Linked Enquiries", "Linked Enquiries", head, body, summary,
                  [("link", "Link Enquiry", None), ("plus", "Create Related Enquiry", NEWENQ), ("eye", "View Enquiry Details", NS["7"]), ("list", "View Link History", NS["16"])],
                  "Linked Enquiries Guidance", ["Link related enquiries (e.g. additional service interest, program expansion, referral or follow-up).",
                                               "Use Link Type to describe the relationship (e.g. Same Supplier, Same Program, Referral, Follow-up).",
                                               "Create a related enquiry when a new enquiry is required (e.g. different program or service area).",
                                               "Keep linked enquiries up to date to maintain a complete enquiry history and support reporting."])


def ns_appointments():
    rows = [["15 Dec 2026<br><small>Tue, 10:00 AM – 11:00 AM</small>", pill(ic("users") + " Supplier Meeting", "purple", cls="lg"),
             subj("Commercial &amp; Capacity Meeting", "Discuss service capacity, pricing approach and next steps for a potential partnership."),
             who2("users", "Microsoft Teams<br>(Online)"), who2("user", *SC_JP), pill(ic("calendar") + " Scheduled", "green", cls="lg"), dots_btn()]]
    body = fbar("Search appointments by subject, location or participant...", [("Appointment Type", "All Types", 0), ("Status", "All Statuses", 0), ("Date Range", "All Dates", 1)]) + \
        table(["Date &amp; Time ↓", "Appointment Type", "Subject", "Location / Method", "Participants", "Status", "Actions"], rows, "v2t compact") + \
        '<div class="spacer"></div>' + pager2("Showing 1 – 1 of 1 appointment")
    head = tab_head("calendar", "Appointments (1)", "Schedule and manage meetings, site visits and follow-up appointments for this enquiry.",
                    btn("Add Appointment", None, "primary", icon="plus", size="sm"))
    summary = side_summary("Appointment Summary", [("Total Appointments", "1"), ("Scheduled", "1"), ("Completed", "0"), ("Cancelled", "0"), ("Rescheduled", "0"), ("No Show", "0")],
                           icon="calendar")
    return ns_tab("Appointments", "Appointments", head, body, summary,
                  [("plus", "Add Appointment", None), ("calendar", "View Calendar", None), ("bell", "Set Reminder", None), ("ext", "Sync to Outlook / Teams", None)],
                  "Appointments Guidance", ["Record all meetings, site visits and follow-up appointments related to this enquiry.",
                                            "Keep appointment details up to date, including participants, method (e.g. in person or online) and agreed next steps.",
                                            "Use the appointment to progress the enquiry (e.g. discuss capacity, pricing, commercial agreement or conversion).",
                                            "Set reminders and update the outcome after the appointment (e.g. meeting notes, actions and due dates)."])


def ns_agreements():
    body = fbar("Search agreements by agreement no., title or service...", [("Agreement Type", "All Types", 0), ("Status", "All Statuses", 0), ("Program", "All Programs", 0),
                                                                           ("Effective Date", "All Dates", 1)]) + \
        head_table(["Agreement No.", "Agreement Title", "Agreement Type", "Program", "Date From", "Date To", "Status", "Linked Services", "Actions"],
                   empty4("handshake", "No Commercial Agreements", "There are no commercial agreements for this supplier yet.",
                          [btn("Create Commercial Agreement", M2_CA, "primary", icon="plus"), btn("Link Existing Agreement", None, icon="link")]))
    head = tab_head("handshake", "Commercial Agreements (0)", "Manage commercial agreements, pricing, service terms and related documentation with this supplier.",
                    btn("Add Commercial Agreement", M2_CA, "primary", icon="plus", size="sm"))
    summary = side_summary("Commercial Agreement Summary", [("Total Agreements", "0"), ("Active", "0"), ("Draft", "0"), ("Expired", "0"), ("Review Due (30 days)", "0")])
    return ns_tab("Commercial Agreements", "Commercial Agreements", head, body, summary,
                  [("plus", "Add Commercial Agreement", M2_CA), ("tag", "Pricing &amp; Rates", None), ("list", "View Service Catalogue", None),
                   ("history", "View Agreement History", NS["16"])],
                  "Commercial Agreements Guidance", ["Record formal or draft commercial agreements with the supplier (e.g. service agreement, referral agreement, capacity agreement).",
                                                     "Capture key details including services, pricing/rates, terms, effective dates and review dates.",
                                                     "Link relevant documents (e.g. signed agreement, terms, pricing schedule) in the Documents tab.",
                                                     "Once an agreement is active, you can use it for estimates, service agreements and invoicing (as applicable)."])


def ns_fees():
    body = fbar("Search fees or invoices by reference, description or service...", [("Type", "All Types", 0), ("Status", "All Statuses", 0), ("Date Range", "All Dates", 1)]) + \
        head_table(["Reference No.", "Type", "Description / Service", "Amount (Inc GST)", "Due Date", "Status", "Linked Agreement", "Actions"],
                   empty4("coins", "No Fees or Invoices", "There are no fees or invoices recorded for this enquiry yet.",
                          [btn("Add Fee or Invoice", None, "primary", icon="plus"), btn("Create Referral Fee", None, icon="file")]))
    head = tab_head("coins", "Fees &amp; Invoices (0)", "View and track referral fees, supplier/broker bills and related invoices for this enquiry.",
                    btn("Add Fee or Invoice", None, "primary", icon="plus", size="sm"))
    summary = side_summary("Fees &amp; Invoices Summary", [("Total Fees &amp; Invoices", "0"), ("Referral Fees (One-off)", "0"), ("Supplier/Broker Bills", "0"),
                                                            ("Total Amount (Inc GST)", "$0.00"), ("Outstanding Amount", "$0.00"), ("Overdue Amount", "$0.00")])
    return ns_tab("Fees & Invoices", "Fees & Invoices", head, body, summary,
                  [("plus", "Add Fee or Invoice", None), ("tag", "Create Referral Fee", None), ("list", "View Transactions", None), ("history", "View Invoice History", None)],
                  "Fees &amp; Invoices Guidance", ["Record and track fees and invoices related to this enquiry.",
                                                  "Referral Fee – a one-off payment for a successful referral (e.g. $200 or $300), based on the referral agreement.",
                                                  "Supplier/Broker Bill – ongoing invoices for services or commercial arrangements (e.g. pricing support, capacity, coordination).",
                                                  "Invoices are created and processed by the Accounts Receivable (AR) team in Module 12 and will be read-only here."])


def ns_documents():
    def doc(icon, color, name, kind, prog, pc, size, when):
        return ['<span class="row">%s<b class="ink">%s</b></span>' % (ic(icon, color), name), kind, pill(prog, pc, cls="lg"), size, who2("user", "Sarah Chen"),
                when, pill(ic("eye") + " Internal", "gray", cls="lg"), ic("more-v")]
    rows = [doc("file-pdf", "red", "Sunrise_Service_Capability.pdf", "Service Information", "Aged Care (SAH)", "purple", "2.4 MB", "28 Nov 2026,<br>10:25am"),
            doc("file-pdf", "red", "Pricing_Rates_Proposal.pdf", "Pricing &amp; Rates", "Aged Care (SAH)", "purple", "1.1 MB", "28 Nov 2026,<br>10:28am"),
            doc("file", "blue2", "Sunrise_Company_Profile.docx", "Company Profile", "All Programs", "blue", "0.8 MB", "28 Nov 2026,<br>10:32am")]
    body = fbar("Search documents by name, keyword or tag...", [("Document Type", "All Types", 0), ("Program", "All Programs", 0), ("Visibility", "All Documents", 0),
                                                               ("Date Range", "All Dates", 1)]) + \
        table(["Document Name ↑", "Document Type", "Program", "File Size", "Uploaded By", "Uploaded Date", "Visibility", "Actions"], rows, "v2t compact", check=True) + \
        pager2("Showing 1 – 3 of 3 documents")
    head = tab_head("file", "Documents (3)", "Store, manage and view all documents related to this enquiry (e.g. proposals, service information, agreements, correspondence).",
                    btn("Upload Document", None, "primary", icon="plus", size="sm"))
    summary = side_summary("Document Summary", [("Total Documents", "3"), ("Service Information", "1"), ("Pricing &amp; Rates", "1"), ("Company / Organisation", "1"),
                                                ("Agreements", "0"), ("Other", "0")])
    return ns_tab("Documents", "Documents", head, body, summary,
                  [("download", "Upload Document", None), ("folder", "Create Folder", None), ("eye", "Preview Document", None), ("download", "Download Selected", None),
                   ("link", "Link to Commercial Agreement", NS["12"])],
                  "Documents Guidance", ["Upload and keep all relevant documents for this enquiry (e.g. service capability, pricing, policies, insurance, agreements).",
                                         "Use clear and consistent file names (e.g. Sunrise_Pricing_2026.pdf).",
                                         "Set the correct document type and program for easier search and reporting.",
                                         "Link key documents to a Commercial Agreement (when available)."])


def ns_notes():
    rows = [["28 Nov 2026<br>10:40 AM", pill(ic("pencil") + " Enquiry Update", "purple", cls="lg"),
             subj("Initial review completed", "Reviewed Sunrise's service capability and market coverage. Suitable fit for Aged Care (SAH). Proceed to schedule commercial &amp; capacity meeting."),
             who2("user", "Sarah Chen"), dots_btn()],
            ["28 Nov 2026<br>10:50 AM", pill(ic("list") + " Next Steps", "yellow", cls="lg"),
             '<b class="ink">Actions after meeting</b><ul class="small" style="margin:2px 0;padding-left:16px"><li>Confirm pricing and service capacity.</li>'
             '<li>Request draft commercial agreement.</li><li>Target conversion to supplier by 15 Dec 2026.</li></ul>', who2("user", "Sarah Chen"), dots_btn()]]
    body = fbar("Search internal notes by keyword...", [("Note Type", "All Types", 0), ("Created By", "All Users", 0), ("Date Range", "All Dates", 1)]) + \
        table(["Date &amp; Time ↓", "Note Type", "Note / Details", "Created By", "Actions"], rows, "v2t compact") + '<div class="spacer"></div>' + pager2("Showing 1 – 2 of 2 notes")
    head = tab_head("file", "Internal Notes (2)", "Record internal-only notes, observations, actions and next steps for this enquiry (not visible to the supplier).",
                    btn("Add Internal Note", None, "primary", icon="plus", size="sm"))
    summary = side_summary("Internal Note Summary", [("Total Internal Notes", "2"), ("Enquiry Update", "1"), ("Next Steps", "1"), ("Action Required", "1")])
    return ns_tab("Internal Notes", "Internal Notes", head, body, summary,
                  [("plus", "Add Internal Note", None), ("eye", "View Note History", NS["16"]), ("clipboard", "Create Follow-up Task", None), ("bell", "Set Reminder", None)],
                  "Internal Notes Guidance", ["Use internal notes to record analysis, decisions, risks, actions and next steps (visible to authorised staff only).",
                                              "Keep notes clear, concise and professional (e.g. meeting outcomes, pricing discussion, supplier suitability).",
                                              "Create a follow-up task or reminder where an action is required."])


def ns_history():
    def r(when, icon, color, act, detail, by, ref):
        return [when, pill(ic(icon) + " " + act, color, cls="lg"), detail, who2("settings" if by == "System" else "user", by), ref]
    rows = [r("30 Nov 2026<br>3:58 PM", "plus", "green", "Enquiry Created", "New supplier enquiry created (ENQ-001358) for Sunrise Community Care Pty Ltd.", "Sarah Chen", "–"),
            r("30 Nov 2026<br>4:00 PM", "pencil", "blue", "Enquiry Updated",
              "Enquiry details updated: %ss (Booking, Funding Budget), Description and Program Interest (Aged Care)." % REASON, "Sarah Chen", "v1.1"),
            r("30 Nov 2026<br>4:05 PM", "users", "purple", "Assigned", "Enquiry assigned to Sarah Chen (Procurement).", "System", "–"),
            r("30 Nov 2026<br>4:10 PM", "chat", "blue", "Interaction Added", "Interaction recorded: Initial discussion, confirm interest in commercial agreement.", "Sarah Chen", "INT-0004"),
            r("15 Dec 2026<br>10:00 AM", "calendar", "purple", "Appointment Scheduled",
              "Supplier Meeting – Commercial &amp; Capacity (15 Dec 2026, 10:00 AM – 11:00 AM, Microsoft Teams).", "Sarah Chen", "APT-0001"),
            r("28 Nov 2026<br>10:40 AM", "file", "yellow", "Internal Note Added", "Initial review completed. Reviewed service capability and market coverage.", "Sarah Chen", "NOTE-0001"),
            r("28 Nov 2026<br>10:50 AM", "file", "yellow", "Internal Note Added",
              "Actions after meeting: confirm pricing, request draft agreement and target conversion by 15 Dec 2026.", "Sarah Chen", "NOTE-0002")]
    body = fbar("Search history by action, user or detail...", [("Activity Type", "All Activities", 0), ("User", "All Users", 0), ("Date Range", "All Dates", 1)]) + \
        table(["Date &amp; Time ↓", "Activity / Action", "Details", "Performed By", "Change / Reference"], rows, "v2t compact tight") + pager2("Showing 1 – 7 of 7 history records")
    head = tab_head("history", "History &amp; Audit", "A complete record of key activities, changes and access for this enquiry.")
    summary = side_summary("Activity Summary", [("Total Activities", "7"), ("Enquiry Created", "1"), ("Updates / Changes", "1"), ("Assignments", "1"), ("Interactions", "1"),
                                                ("Appointments", "1"), ("Internal Notes", "2")])
    return ns_tab("History & Audit", "History & Audit", head, body, summary,
                  [("download", "Download History (PDF)", None), ("file", "View Audit Log", None), ("history", "View Version History", None)],
                  "History &amp; Audit Guidance", ["Records a complete, time-stamped history of key actions, changes and user activities for this enquiry.",
                                                  "Includes enquiry creation, updates, assignment, interactions, appointments, documents and internal notes.",
                                                  "Use the filters to find specific activities, users or date ranges.",
                                                  "Download or view the audit log for compliance and reporting (read-only)."])
