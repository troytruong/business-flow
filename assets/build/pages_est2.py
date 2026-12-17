"""Estimates — the 2026-12 mockups: the Estimates dashboard and the four New Estimate flows.

Client estimates (New client, Existing client) and commercial estimates (New Supplier, Existing Supplier) share a
four-step wizard (Start Details → Services & Pricing → Review & Price → Finalise), an "Add Services" modal and a
"Finalised Successfully" modal.
"""
from lib import *
import pages_client as CL
from pages_enq2 import (app2, hsteps, key_info, guidance, overlay, side_summary, quick_list, status_dot, section_head,
                        _PEOPLE, _REST, NCL, NS, REASON)

CL.SIDEBARS["v2est"] = ([("Dashboard", "home", INDEX)] + _PEOPLE[:3] + [("Estimates", "calc", EST_DASH)] + _PEOPLE[3:] +
                        [("Brokers & Intermediaries", "user", None), ("PLANNING", True), ("Calculator", "calc", CALC),
                         ("Funding Plans", "file-dollar", None), ("Service Agreements", "clipboard", M2_DASH)] + _REST)
CL.BRANDS["v2est"] = ("ATS Pro Care", "ATS Tech Zone")
CL.HELP["v2est"] = ("View user guide or contact support.", True)
SRC3 = "Search clients, organisations, brokers, enquiries, estimates, services, documents..."


def app3(title, content):
    return app2(title, content, "v2est", "Estimates", search=SRC3)


# ---------------------------------------------------------------------------
# Flow pages
# ---------------------------------------------------------------------------
_FLOW = {"W": "1.html", "S": "2.html", "M": "2.1.html", "R": "3.html", "F": "4.html", "D": "5.html"}
N = {k: ENN + v for k, v in _FLOW.items()}
X = {k: ENE + v for k, v in _FLOW.items()}
CN = {k: ECN + v for k, v in _FLOW.items()}
CE = {k: ECE + v for k, v in _FLOW.items()}

EST_STEPS = ["Start Details", "Services &amp; Pricing", "Review &amp; Price", "Finalise"]


def steps_of(f):
    return [f["W"], f["S"], f["R"], f["F"]]


# ---------------------------------------------------------------------------
# Components
# ---------------------------------------------------------------------------
def est_wf(items, cur, title="Estimate Workflow", ticks=True):
    """items: (title, sub); steps before cur are done (green tick unless ticks=False), cur is highlighted."""
    rows = []
    for i, (t, s) in enumerate(items, 1):
        done = ticks and i < cur
        st = "done" if done else ("cur" if i == cur else "")
        rows.append('<li class="%s"><i>%s</i><div><b>%s</b><small>%s</small></div></li>' % (st, ic("check") if done else i, t, s))
    return card(title, '<ol class="ewf">%s</ol>' % "".join(rows), icon="layers", hcls="plain", cls="side")


def how(items):
    return card("How this works", '<ul class="gl">%s</ul>' % "".join("<li>%s<span>%s</span></li>" % (ic("check"), t) for t in items),
                icon="bolt", color="yellow", hcls="plain", cls="side")


def wwbc(rows, hl=()):
    """What will be created: (label, value); labels in hl are highlighted."""
    return card("What will be created", '<dl class="wwb">%s</dl>' % "".join(
        '<dt class="%s">%s</dt><dd class="%s">%s</dd>' % ("hl" if k in hl else "", k, "hl" if k in hl else "", v) for k, v in rows),
        icon="clipboard", hcls="plain", cls="side")


def est_page(title, crumb, head_title, head_sub, step, targets, main, footer, side, side_w="300px"):
    left = crumbs([("Estimates", EST_DASH), (crumb, None)]) + page_head(head_title, head_sub, "layers") + \
        '<div class="estp">%s</div>' % hsteps(EST_STEPS, step, targets) + main + '<div class="row between mt">%s</div>' % footer
    return app3(title, '<div class="g v2grid" style="--cols:minmax(0,1fr) %s"><div class="gc">%s</div><div class="gc stack">%s</div></div>' % (
        side_w, left, "".join(side)))


def foot2(left, *right):
    return left + '<div class="row">%s</div>' % "".join(right)


def ctx(items, extra=""):
    """Context strip: (icon, label, value)."""
    return '<div class="card ctxs">%s%s</div>' % ("".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in items), extra)


def opt2(title, sub, icon, on, target, color=""):
    return '<a class="opt2 %s" href="%s"><span class="o2-ic %s">%s</span><div><b>%s</b><small>%s</small></div><span class="rk-rd">%s</span></a>' % (
        "on" if on else "", L(target), color, ic(icon), title, sub, ic("check") if on else "")


def sect(icon, title, body, extra=""):
    return '<div class="card esect"><div class="es-h">%s<b>%s</b>%s</div>%s</div>' % (ic(icon), title, extra, body)


# Services (one shared set of three lines — the mockups use the same numbers everywhere)
SVC = [dict(n="1", name="Personal Care", desc="Assistance with personal care and daily living", code="PC-001", cat=("Personal Care", "green"), unit="Hour",
            qty="5.00", freq="Weekly", units="65.00", rate="$72.00", crate="50%", camt="$36.00", net="$36.00", cost="$3,900.00", rev="$4,680.00",
            gp="$780.00", m="16.7%"),
       dict(n="2", name="Domestic Assistance", desc="General household cleaning and home support", code="DA-002", cat=("Domestic Assistance", "pink"),
            unit="Hour", qty="3.00", freq="Weekly", units="39.00", rate="$66.00", crate="25%", camt="$16.50", net="$49.50", cost="$2,106.00",
            rev="$2,574.00", gp="$468.00", m="18.2%"),
       dict(n="3", name="Community Access", desc="Support to access community, social and recreational activities", code="CA-003",
            cat=("Community Access", "green"), unit="Hour", qty="2.00", freq="Weekly", units="26.00", rate="$72.00", crate="0%", camt="$0.00",
            net="$72.00", cost="$1,560.00", rev="$1,872.00", gp="$312.00", m="16.7%")]
SVC_TOT = dict(units="130.00", camt="$1,638.00", cost="$7,566.00", rev="$9,126.00", gp="$1,560.00", m="17.1%")
HEAD = {"n": "#", "svc": "Service", "code": "Service<br>Code", "cat": "Category", "prog": "Program", "unit": "Unit", "qty": "Qty.", "freq": "Freq.",
        "units": "Total<br>Units", "rate": '<span class="blue">Service Rate<br>(Excl. GST)</span>', "crate": "Client<br>Contribution<br>Rate",
        "camt": "Client<br>Contribution<br>Amount<br>(Excl. GST)", "net": '<span class="blue">Net Service<br>Rate<br>(Excl. GST)</span>',
        "cost": "Total Cost<br>(Excl. GST)", "rev": "Total Revenue<br>(Excl. GST)", "gp": "Gross<br>Profit<br>(Excl. GST)", "m": "Margin<br>%", "act": "Actions", "act2": "Actions", "qtys": "Qty", "freqs": "Freq.",
        "gov": "Government", "scost": "Supplier Cost"}
HL = {"crate", "camt", "gov"}


def svc_table(cols, check=False, desc=False, head=None, rows=None, tot=None, tot_label="Totals (3 services)"):
    head = dict(HEAD, **(head or {}))
    rows = rows or SVC
    tot = SVC_TOT if tot is None else tot

    def cell(r, c):
        if c == "svc":
            return "<b>%s</b>%s" % (r["name"], '<small class="d">%s</small>' % r["desc"] if desc else "")
        if c == "cat":
            return pill(r["cat"][0], r["cat"][1])
        if c == "prog":
            return r.get("prog", "Aged Care<br>(SAH)")
        if c == "act":
            return '<span class="blue b">•••</span>'
        if c == "act2":
            return '<span class="acts2">%s%s</span>' % (ic("pencil"), ic("more-v"))
        if c == "qtys":
            return '<span class="qstep"><i>%s</i><b>%s</b><i>%s</i></span>' % (ic("minus"), r["qty"], ic("plus"))
        if c == "freqs":
            return sel_(r["freq"])
        if c == "unit":
            return '<span class="blue">%s</span>' % r[c] if check else r[c]
        return r.get(c, "")
    th = ('<th class="ck"><input type="checkbox"></th>' if check else "") + "".join('<th class="%s">%s</th>' % ("hl" if c in HL else "", head[c]) for c in cols)
    body = "".join("<tr>%s%s</tr>" % ('<td class="ck"><input type="checkbox" checked></td>' if check else "",
                                       "".join('<td class="%s">%s</td>' % (("hl " if c in HL else "") + "c-" + c, cell(r, c)) for c in cols)) for r in rows)
    first = True
    tf = '<td class="ck"></td>' if check else ""
    for c in cols:
        if c in ("n",) and first:
            continue
        if first:
            tf += '<td colspan="%d"><b>%s</b></td>' % (2 if cols[0] == "n" else 1, tot_label)
            first = False
            continue
        tf += '<td class="%s"><b>%s</b></td>' % ("hl" if c in HL else "", tot.get(c, "-" if c not in ("act", "act2") else ""))
    return '<div class="tbl-wrap"><table class="tbl etbl"><thead><tr>%s</tr></thead><tbody>%s</tbody><tfoot><tr>%s</tr></tfoot></table></div>' % (th, body, tf)


def contrib(rate_head="Contribution Rate<br>(Indicative)", amt_head="Contribution Total<br>(Excl. GST)", note="Indicative only – based on client's personal circumstances.<br>Final amount subject to aged care assessment confirmation.",
            da="$468.00", thead=True):
    rows = "".join("<tr><td>%s</td><td>%s</td><td>%s</td></tr>" % r for r in [("Personal Care (PC-001)", "50%", "$1,170.00"),
                                                                             ("Domestic Assistance (DA-002)", "25%", da), ("Community Access (CA-003)", "0%", "$0.00")])
    t = ('<table class="tbl ctb">%s<tbody>%s</tbody>'
         '<tfoot><tr><td colspan="2"><b>Total Client Contribution (Excl. GST)</b></td><td><b>$1,638.00</b></td></tr></tfoot></table>') % (
        '<thead><tr><th>Service (Code)</th><th>%s</th><th>%s</th></tr></thead>' % (rate_head, amt_head) if thead else "", rows)
    return card("Client Contribution Summary", t + ('<p class="cnote">%s%s</p>' % (ic("info"), note) if note else ""), icon="users", hcls="plain", cls="sub")


def totals(rows=None, total=("Total (Incl. GST)", "$10,038.60")):
    rows = rows or [("Total Cost (Excl. GST)", "$7,566.00"), ("Total Revenue (Excl. GST)", "$9,126.00"), ("Client Contribution (Excl. GST)", "$1,638.00"),
                    ("Net Funding / Claimable (Excl. GST)", "$7,488.00"), ("GST (10%)", "$912.60")]
    return card("Estimate Totals", '<dl class="etot">%s</dl><div class="etot-t"><b>%s</b><b>%s</b></div>' % (
        "".join("<dt>%s</dt><dd>%s</dd>" % r for r in rows), total[0], total[1]), icon="calc", hcls="plain", cls="sub")


def ticks_card(title, items, icon="file", bullets=False):
    if bullets:
        body = '<ul class="bul">%s</ul>' % "".join("<li>%s</li>" % t for t in items)
    else:
        body = '<ul class="chkl blue">%s</ul>' % "".join("<li>%s<span>%s</span></li>" % (ic("check"), t) for t in items)
    return card(title, body, icon=icon, hcls="plain", cls="sub")


def controls(contrib_label, contrib_ctl):
    return '<div class="ectl">%s%s%s</div>' % (
        '<div class="row">%s%s</div>' % (ic("calendar", "blue2"), fld("Estimate Period", sel_("01 Jan 2027 – 31 Mar 2027 (13 weeks)"))),
        '<div class="row">%s%s</div>' % (ic("layers", "blue2"), fld("Pricing View", '<span class="radios"><span class="on"><i></i>Client Rate (Excl. GST)</span><span><i></i>Client Rate (Incl. GST)</span></span>')),
        '<div class="row">%s%s</div>' % (ic("users", "blue2"), fld(contrib_label + " " + ic("info"), contrib_ctl)))


def svc_actions(modal):
    return '<div class="row mt-s">%s%s%s</div>' % (btn("Add Services", modal, "primary", icon="plus", size="sm"), btn("Remove Selected", None, icon="trash", size="sm"),
                                                  btn("Recalculate", None, icon="refresh", size="sm"))


def ready_banner(text, title="Estimate Ready to Finalise"):
    return '<div class="okbanner">%s<div><h2>%s</h2><p>%s</p></div></div>' % ('<span class="ib green lg">%s</span>' % ic("check"), title, text)


def overview(items, chips, total="$10,038.60"):
    """Estimate Overview card with a total box and a chips row."""
    return '<div class="g" style="--cols:minmax(0,1fr) 170px">%s%s</div>%s' % (
        card("Estimate Overview", '<div class="ctxs flat">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in items),
             icon="calendar", hcls="plain", cls="sub"),
        '<div class="card totbox">%s<small>Total (Incl. GST)</small><b>%s</b></div>' % (ic("coins"), total),
        '<div class="card chips2">%s</div>' % '<span class="sep"></span>'.join(chips))


def checklist(items):
    return card("Final Review Checklist", '<p class="small" style="margin:0 0 6px">Confirm all key items are complete and correct.</p><ul class="chkl">%s</ul>' % "".join(
        "<li>%s<span>%s</span></li>" % (ic("check-circle", "green"), t) for t in items), icon="list-check", hcls="plain", cls="sub")


def success(sub, est_title, est_no, est_lines, est_pill, enq_title, enq_no, enq_lines, enq_pill, buttons, fin=None, close=None,
            fin_title="Financial Summary (Excl. GST)"):
    fin = fin or [("Total Revenue", "$9,126.00", ""), ("Total Cost", "$7,566.00", ""), ("Gross Profit", "$1,560.00", "green"), ("Gross Margin", "17.1%", "green")]
    box = lambda icon, t, no, lines, p: '<div class="sbox">%s<div style="flex:1"><b>%s</b><a class="sb-no" href="#">%s</a><small>%s</small></div>%s</div>' % (
        '<span class="sb-ic">%s</span>' % ic(icon), t, no, "<br>".join(lines), p)
    inner = ('<a class="x" href="%s">%s</a><div class="succ">%s<h2>Estimate Finalised Successfully</h2><p>%s</p></div>%s<div class="slink">%s</div>%s'
             '<div class="sfin"><div class="sf-h">%s<b>%s</b></div><div class="sf-g">%s</div></div><div class="row sbtns">%s</div>') % (
        L(close), ic("x"), '<span class="succ-ic">%s</span>' % ic("check"), sub, box("layers", est_title, est_no, est_lines, est_pill), ic("link"),
        box("clipboard", enq_title, enq_no, enq_lines, enq_pill), ic("bars"), fin_title,
        "".join('<div class="%s"><small>%s</small><b>%s</b></div>' % (c, k, v) for k, v, c in fin), "".join(buttons))
    return overlay('<div class="ovb">%s</div>' % inner, "modal", "min(560px, 50vw)")


def with_overlay(page, ov):
    return page.replace("</main>", ov + "</main>", 1)


# ---------------------------------------------------------------------------
# Client estimates — shared side cards
# ---------------------------------------------------------------------------
WF_CLIENT = [("Start Details", "Choose estimate type, client and enquiry handling."), ("Services &amp; Pricing", "Select services, add quantities, and set pricing."),
             ("Review &amp; Price", "Review estimate details, pricing, and totals."), ("Finalise", "Confirm and create the estimate (and linked enquiry).")]
WF_DONE = [("Start Details", "Client and enquiry details captured."), ("Services &amp; Pricing", "Services, quantities and pricing configured.")]


def wf_client(cur, done=None, rest=None):
    done = done or WF_DONE
    items = done[:cur - 1] + (rest or WF_CLIENT)[cur - 1:]
    return est_wf(items, cur)


def est_type_and_who(flow, existing):
    t = sect("layers", "Estimate Type", '<div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
        opt2("Client Estimate", "For a client, prospective client, or walk-in person.", "users", True, flow["W"]),
        opt2("Commercial Estimate", "For a supplier, broker, referrer, or organisation.", "building", False, CE["W"])))
    w = sect("users", "Who is this estimate for?", '<div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
        opt2("Find Existing Client / Enquiry", "Search for an existing client or enquiry and<br>the system will use the match.", "search", existing, X["W"]),
        opt2("New Client", "For creating a new client estimate<br>when no existing record is found.", "user-plus", not existing, N["W"])))
    return t + w


def n_start():
    handling = sect("send", "Enquiry Handling", '<div class="ehand"><div class="row">%s<b>Automatic Enquiry Process</b></div><div>%s%s</div></div>' % (
        ic("refresh", "blue2"), '<div class="etk">%sIf a matching enquiry is found, the system will automatically link the estimate to that enquiry.</div>' % ic("check"),
        '<div class="etk">%sIf no enquiry is found, the system will automatically create a new enquiry where estimate is saved or finalised.</div>' % ic("check")))
    details = sect("user", "Client Details", hgrid2([
        ("Client Name", inp("Grace Nguyen", icon_r="user"), True), ("Program", sel_("Aged Care (SAH)"), True),
        ("Date of Birth", inp("15 Mar 1952", icon_r="calendar"), False), ("Residential Suburb", inp("Parramatta NSW", icon_r="search"), True),
        ("Phone", inp("0412 555 810"), True), ("Estimate Name", inp("In-home Support – Initial Estimate"), True),
        ("Email", inp("grace.nguyen@email.com"), False), ("Priority", sel_('<span class="sdot orange"></span>Medium'), False)]) +
        '<div class="hgrid2 one"><label>Notes</label>%s</div>' % ta("Initial estimate for in-home support and domestic assistance. Discussed at community convention."),
        pill("(Client Estimate)", "purple"))
    main = est_type_and_who(N, False) + handling + details
    footer = foot2(btn("Back to Dashboard", EST_DASH, size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Services &amp; Pricing", N["S"], "primary", size="lg", icon_r="arrow-r"))
    side = [est_wf(WF_CLIENT, 1), how(["Search for an existing client or enquiry first.", "The system auto-links to an existing enquiry if a match is found.",
                                       "If no enquiry is found, the system auto-creates a new enquiry when the estimate is saved or finalised.",
                                       "Continue to Services &amp; Pricing to add services and estimate costs."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Client", "Grace Nguyen"), ("Program", "Aged Care (SAH)"),
                  ("Enquiry", "Auto-linked to an existing enquiry if found, otherwise a new enquiry will be auto-created when the estimate is saved or finalised.")])]
    return est_page("Start New Estimate — New Client", "Start New Estimate", "Start New Estimate",
                    "Start a client or commercial estimate, and optionally link it to an existing enquiry or create a new enquiry automatically.", 1, steps_of(N), main, footer, side, "390px")


def hgrid2(pairs):
    """pairs: (label, control, required[, row span])"""
    out = []
    for p in pairs:
        l, c, r = p[:3]
        st = ' style="grid-row:span %d"' % p[3] if len(p) > 3 else ""
        out.append('<label%s>%s%s</label><div%s>%s</div>' % (st, l, ' <span class="req">*</span>' if r else "", st, c))
    return '<div class="hgrid2">%s</div>' % "".join(out)


def n_services():
    main = ctx([("user", "Client", "Michael Tran (New Client)"), ("users", "Program", "Aged Care (SAH)"), ("calendar", "Estimated Period", "01 Jan 2027 – 31 Mar 2027 (13 weeks)"),
                ("link", "Linked Enquiry", "Will be created on save " + ic("info"))]) + \
        sect("layers", "Services &amp; Pricing", '<p class="small es-sub">Select services, set quantities, pricing, and client contribution for this client estimate.</p>' +
             controls("Client Contribution <small>(Based on Client's Circumstances)</small>", sel_("Part pensioner"))) + \
        svc_actions(N["M"]) + '<div class="card mt-s">%s</div>' % svc_table(["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "rate", "crate", "camt", "net",
                                                                            "cost", "rev", "gp", "m", "act"], check=True) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (contrib(), totals(), ticks_card("Service Notes", [
            "Initial estimate for new client (Michael Tran).", "Services, pricing and client contribution are based on client's personal circumstances (Part pensioner).",
            "Contribution rates are indicative until assessment is verified.", "Estimate period: 01 Jan 2027 – 31 Mar 2027 (13 weeks).",
            "Review and update after assessment if required."]))
    footer = foot2(btn("Back to Start Details", N["W"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Review &amp; Price", N["R"], "primary", size="lg", icon_r="arrow-r"))
    side = [wf_client(2, rest=[WF_CLIENT[0], ("Services &amp; Pricing", "Select services, set quantities, and pricing for this client."),
                               ("Review &amp; Price", "Review estimate details, pricing and totals."), WF_CLIENT[3]]),
            how(["Search for an existing client or create a new client record if not found.", "Link to an existing enquiry or create a new enquiry automatically on save.",
                 "Add services, set quantities and pricing.", "Apply client contribution based on personal circumstances.", "Review totals and update if needed."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Client", "Michael Tran (New Client)"), ("Enquiry", "Will be created on save"), ("Program", "Aged Care (SAH)"),
                  ("Services", "3 services (see list)"), ("Client Contribution", "Applied (Part pensioner)"), ("Total (Incl. GST)", "<b>$10,038.60</b>")], hl=("Client Contribution",))]
    return est_page("New Client — Services & Pricing", "New Client – Services &amp; Pricing", "New Client – Services &amp; Pricing",
                    "Select services, set quantities, pricing, and client contribution for this client estimate.", 2, steps_of(N), main, footer, side)


def n_review():
    main = ctx([("clipboard", "Estimate Type", "Client Estimate"), ("user", "Client", "Olivia Bennett (New Client)"), ("layers", "Program", "Aged Care (SAH)"),
                ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027 (13 weeks)"), ("link", "Linked Enquiry", "Will be created on finalise " + ic("info"))],
               btn("Edit", N["W"], icon="pencil", size="sm")) + \
        sect("layers", "Services &amp; Pricing (3)", svc_table(["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "units", "rate", "crate", "camt", "net", "cost",
                                                                "rev", "gp", "m", "act"], head={"net": '<span class="blue">Net Service<br>Rate<br>(After<br>Contribution)</span>'})) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (contrib(rate_head="Contribution Rate<br>(Advised)", amt_head="Contribution Amount<br>(Excl. GST)"), totals(),
                                                                         ticks_card("Review Notes", [
                                                                             "Estimate reviewed for Olivia Bennett.", "Client contribution applied based on personal circumstances: Part pensioner.",
                                                                             "3 services included: Personal Care 50%, Domestic Assistance 25%, Community Access 0%.",
                                                                             "New enquiry will be created when finalised.", "Review complete and ready to proceed."]))
    footer = foot2(btn("Back to Services &amp; Pricing", N["S"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Finalise", N["F"], "primary", size="lg", icon_r="arrow-r"))
    side = [wf_client(3, rest=[WF_CLIENT[0], WF_CLIENT[1], ("Review &amp; Price", "Review estimate details, pricing and totals."), WF_CLIENT[3]]),
            how(["Review the final services, pricing, contribution and totals.", "Confirm that pricing, contribution rates and amounts are correct.",
                 "Check the summary totals and review notes for completeness.", "Proceed to finalise to create the estimate and new enquiry."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Client", "Olivia Bennett (New Client)"), ("Enquiry", "Will be created on finalise"), ("Program", "Aged Care (SAH)"),
                  ("Services", "3 services"), ("Client Contribution", "Applied (see summary)"), ("Total (Incl. GST)", "<b>$10,038.60</b>")], hl=("Client Contribution",))]
    return est_page("Start New Estimate — Review & Price", "Start New Estimate", "Start New Estimate",
                    "Review estimate details, service pricing, client contribution and totals.", 3, steps_of(N), main, footer, side)


FIN_COLS = ["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "rate", "camt", "cost", "rev", "gp", "m"]


def n_final():
    chips = ['%s Linked Enquiry: <b>ENQ-001362 (New – auto-created)</b> %s' % (ic("link"), ic("info")),
             '%s Client Contribution: <span class="hlt">Applied (Part pensioner)</span>' % ic("users"),
             '%s Assessment Status: Indicative (pending assessment) %s' % (ic("file"), ic("info"))]
    main = ready_banner("All details, services, pricing and contribution have been reviewed. You can now create the estimate and link it to a new enquiry.") + \
        overview([("calendar", "Estimate Type", "Client Estimate"), ("user", "Client", "Olivia Bennett (New Client)"), ("layers", "Program", "Aged Care (SAH)"),
                  ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027 (13 weeks)")], chips) + \
        '<div class="g mt-s" style="--cols:0.72fr 1.9fr">%s%s</div>' % (
            checklist(["Client details reviewed and confirmed.", "Services, quantities and pricing added (3 services).",
                       "Client contribution applied based on personal circumstances (Part pensioner – indicative).", "Revenue, cost and margin reviewed.",
                       "Estimate period, GST and totals confirmed.", "All required information complete."]),
            card("Services &amp; Pricing Summary (3)", '<div class="esm">%s</div>' % svc_table(FIN_COLS), icon="box", hcls="plain", cls="sub")) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1fr">%s%s%s</div>' % (contrib(), totals(), card("Estimate Record", '<dl class="wwb">%s</dl>' % "".join(
            "<dt>%s</dt><dd>%s</dd>" % r for r in [("Estimate Record", '<a class="lnk b" href="#">EST-004925</a>'), ("Client", "Olivia Bennett (New Client)"),
                                                   ("Program", "Aged Care (SAH)"), ("Services", "3 services"), ("Client Contribution", "Applied (Part pensioner)"),
                                                   ("Status", "Ready to finalise")]), icon="file", hcls="plain", cls="sub"))
    footer = foot2(btn("Back to Review &amp; Price", N["R"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Create &amp; View PDF", None, size="lg", icon="file"), btn("Finalise Estimate", N["D"], "primary", size="lg", icon_r="arrow-r"))
    side = [est_wf(WF_DONE + [("Review &amp; Price", "Review estimate details, pricing and totals."), WF_CLIENT[3]], 4),
            how(["Finalise the estimate to create an estimate record.", "A new enquiry will be created automatically (ENQ-001362) and linked to this estimate.",
                 "The estimate will be saved with a unique estimate number (EST-004925).", "You can view, download or share the estimate (PDF) after finalising."]),
            wwbc([("Estimate Record", "EST-004925 (Finalised)"), ("Linked Enquiry", "ENQ-001362 (New)"), ("Client", "Olivia Bennett (New Client)"), ("Program", "Aged Care (SAH)"),
                  ("Services", "3 services (see list)"), ("Outputs", "Estimate PDF (optional) for sharing with the client.")])]
    return est_page("Finalise Estimate — New Client", "Finalise Estimate", "Finalise Estimate",
                    "Confirm the reviewed details, pricing, client contribution and create the estimate (and linked enquiry).", 4, steps_of(N), main, footer, side)


def n_done():
    ov = success("Your client estimate and new enquiry have been created and linked.", "Client Estimate", "EST-004925",
                 ["Client: Olivia Bennett", "Program: Aged Care (SAH)", "Period: 01 Jan 2027 – 31 Mar 2027"], pill(ic("check") + " Finalised", "green", cls="lg"),
                 "New Enquiry", "ENQ-001362", ["Client: Olivia Bennett", "Automatically created and linked to EST-004925"], pill("New", "blue", cls="lg"),
                 [btn("View New Enquiry<br>(ENQ-001362)", HOME, icon="ext"), btn("View Estimate<br>(EST-004925)", EST_DASH, icon="ext"),
                  btn("Back to Estimates", EST_DASH, "primary", icon="arrow-l")], close=N["F"])
    return with_overlay(n_final(), ov).replace("<title>Finalise Estimate — New Client", "<title>Estimate Finalised Successfully — New Client", 1)


# ---------------------------------------------------------------------------
# Existing client (Grace Nguyen, CLT-001458, ENQ-001379)
# ---------------------------------------------------------------------------
GN_CTX = [("clipboard", "Estimate Type", "Client Estimate"), ("user", "Linked Client", "Grace Nguyen (CLT-001458)"), ("layers", "Program", "Aged Care (SAH)"),
          ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027 (13 weeks)")]
GN_WWB = [("Estimate Type", "Client Estimate"), ("Client", "Grace Nguyen (CLT-001458)"), ("Enquiry", "ENQ-001379 (linked)"), ("Program", "Aged Care (SAH)"),
          ("Services", "3 services (see list)"), ("Client Contribution", "Applied (see summary)"), ("Total (Incl. GST)", "<b>$10,038.60</b>")]
GN_NOTES = ["Client contribution is applied based on Grace Nguyen's assessed part contribution.", "Personal Care: 50% contribution rate.",
            "Domestic Assistance: 25% contribution rate.", "Community Access: 0% contribution rate.", "Pricing from Pricing Book v2.3, effective 01 Jan 2027."]
def enq_link():
    return '<a class="lnk u" href="%s">ENQ-001379</a> (linked)' % L(HOME)


def x_start():
    res = [('<input type="radio" checked>', pill(ic("link") + " Client + Enquiry", "green", cls="round"), "CLT-001458<br>ENQ-001379",
            "<b>Grace Nguyen</b><br><small>In-home Support – Community Convention</small>", "Aged Care (SAH)", pill(ic("check-circle") + " Enquiry Open", "green"), "30 Nov 2026"),
           ('<input type="radio">', pill(ic("user") + " Client Only", "gray", cls="round"), "CLT-001458", "Grace Nguyen", "Aged Care (SAH)", "—", "30 Nov 2026"),
           ('<input type="radio">', pill(ic("link") + " Enquiry Only", "purple", cls="round"), "ENQ-001502", "Grace Nguyen – Home Modifications", "Aged Care (SAH)",
            pill(ic("check-circle") + " Enquiry Open", "green"), "28 Nov 2026")]
    find = sect("search", "Find Client or Enquiry", '<div class="row">%s%s<small class="muted" style="max-width:190px">Search by client name, phone, email, Client ID or Enquiry ID.</small></div>' % (
        '<div style="flex:1">%s</div>' % inp("Grace Nguyen", icon="search", icon_r="x"), btn("Search", None, "primary")) +
        table(["", "Match Type", "ID", "Name / Enquiry", "Program", "Status", "Updated On"], [list(r) for r in res], "v2t compact sel1"))
    cd = card("Client Details " + pill("(Selected)", "purple"), kv([("Client Name", "Grace Nguyen"), ("Date of Birth", "15 Mar 1952 (73 years)"), ("Phone", "0412 555 810"),
                                                                  ("Email", "grace.nguyen@email.com"), ("Residential Suburb", "Parramatta NSW")], k="130px"), icon="user", hcls="plain", cls="sub")
    le = card("Linked Enquiry " + pill("(Auto-linked)", "green"), kv([("Enquiry ID", '<a class="lnk u" href="%s">ENQ-001379</a>' % L(HOME)),
                                                                    ("Enquiry Name", "In-home Support – Community Convention"), ("Program", "Aged Care (SAH)"),
                                                                    ("Status", pill(ic("check-circle") + " Enquiry Open", "green")), ("Updated On", "30 Nov 2026")], k="110px"),
              icon="link", acts=btn("Change", None, icon="pencil", size="xs"), hcls="plain", cls="sub")
    main = est_type_and_who(X, True) + find + g("1fr 1fr", cd, le)
    footer = foot2(btn("Back to Dashboard", EST_DASH, size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Services &amp; Pricing", X["S"], "primary", size="lg", icon_r="arrow-r"))
    side = [est_wf(WF_CLIENT, 1), how(["Search for an existing client or enquiry first.", "The system auto-links to a matching enquiry if found.",
                                       "If no enquiry is found, the system auto-creates a new enquiry when the estimate is saved or finalised.",
                                       "Continue to Services &amp; Pricing to add services and estimate costs."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Client", "Grace Nguyen (CLT-001458)"), ("Enquiry", "ENQ-001379 (linked)"), ("Program", "Aged Care (SAH)")])]
    return est_page("Start New Estimate — Existing Client", "Start New Estimate", "Start New Estimate",
                    "Start a client or commercial estimate, and optionally link it to an existing enquiry or create a new enquiry automatically.", 1, steps_of(X), main, footer, side, "390px")


def x_services():
    ctl = controls("Client Contribution <small>(Based on Personal Circumstances)</small>", sel_("Part pensioner"))
    bar = '<div class="cbar">%s <span>Linked Client: Grace Nguyen (CLT-001458)</span><span>Client Situation: <b>Assessed - Part Contribution</b></span><span class="sp"></span>%s</div>' % (
        ic("users"), btn("View Details", None, size="xs"))
    cols = ["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "rate", "crate", "camt", "net", "cost", "rev", "gp", "m", "act"]
    howi = ["Add or remove services for this estimate.", "Set quantities, frequency and service rates.",
            "Choose the client's personal circumstances (e.g. part pensioner, full pensioner, CSHC holder) to apply the correct contribution rates.",
            "Recalculate to update totals.", "Review the summary before proceeding to Review &amp; Price."]
    main = ctx(GN_CTX + [("link", "Linked Enquiry", enq_link() + " " + ic("info"))]) + \
        sect("layers", "Services &amp; Pricing", '<p class="small es-sub">Select services, set quantities, pricing, and client contribution for this client estimate.</p>' + ctl + bar) + \
        svc_actions(X["M"]) + '<div class="card mt-s">%s</div>' % svc_table(cols, check=True) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (contrib(rate_head="Contribution<br>Rate", note=None), totals(), ticks_card("Service Notes", GN_NOTES))
    footer = foot2(btn("Back to Start Details", X["W"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Review &amp; Price", X["R"], "primary", size="lg", icon_r="arrow-r"))
    side = [wf_client(2, rest=[WF_CLIENT[0], ("Services &amp; Pricing", "Select services, set quantities and pricing for this client estimate."),
                               ("Review &amp; Price", "Review estimate details, pricing and totals."), WF_CLIENT[3]]), how(howi), wwbc(GN_WWB, hl=("Client Contribution",))]
    return est_page("Start New Estimate — Services & Pricing", "Start New Estimate", "Start New Estimate",
                    "Add services, set pricing and client contribution, and review the total estimate.", 2, steps_of(X), main, footer, side)


def x_review():
    main = ctx(GN_CTX + [("link", "Linked Enquiry", enq_link())]) + \
        sect("box", "Services &amp; Pricing (3)", svc_table(["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "rate", "crate", "camt", "net", "cost", "rev", "gp", "m"],
                                                             desc=True, tot_label="Total (3 services)")) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (
            contrib(note=None, da="$643.50", thead=False), totals(),
            ticks_card("Pricing Review Notes", ["Pricing applied from Pricing Book v2.3 (effective 01 Jan 2027).",
                                                "Client contribution based on Grace Nguyen's approved assessment (Income &amp; Means Test).",
                                                "3 services: Personal Care (50%), Domestic Assistance (25%), Community Access (0%).",
                                                "Estimate period: 01 Jan 2027 – 31 Mar 2027 (13 weeks).", "Total (Incl. GST): $10,038.60."], bullets=True)) + \
        '<div class="card mt-s"><div class="g" style="--cols:200px 1fr">%s%s</div></div>' % (
            '<div class="row top">%s<div><b class="ink">Review Notes</b><br><small>Add notes from your review (optional).</small></div></div>' % ic("chat"),
            ta("", "Enter review notes (e.g. pricing confirmation, assessment reference, client discussions)...", count="0 / 1,000", h="48px"))
    footer = foot2(btn("Back to Services &amp; Pricing", X["S"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Finalise", X["F"], "primary", size="lg", icon_r="arrow-r"))
    side = [est_wf([WF_DONE[0], ("Services &amp; Pricing", "Services, quantities and pricing added."), ("Review &amp; Price", "Review estimate details, pricing and totals."),
                    WF_CLIENT[3]], 3),
            how(["Review all estimate details and pricing.", "Confirm client contribution and funding.", "Review calculated totals and margin.", "Add review notes for record.",
                 "Return to Services &amp; Pricing to make any changes.", "Proceed to Finalise to create the estimate and update the linked enquiry."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Estimate Record", "EST-004923 (draft)"), ("Client", "Grace Nguyen (CLT-001458)"), ("Linked Enquiry", "ENQ-001379 (linked)"),
                  ("Services", "3 services"), ("Client Contribution", "Applied (see summary)"), ("Total (Incl. GST)", "<b>$10,038.60</b>")], hl=("Client Contribution",))]
    return est_page("Start New Estimate — Review & Price (Existing Client)", "Start New Estimate", "Start New Estimate",
                    "Review estimate details, apply pricing, confirm client contribution and totals.", 3, steps_of(X), main, footer, side)


def x_final():
    chips = ['%s Linked Enquiry: %s' % (ic("link"), enq_link()), '%s Client Contribution: <span class="hlt">Indicative (assessment pending)</span>' % ic("info"),
             '%s Assessment Status: Pending confirmation' % ic("file")]
    main = ready_banner("All details, services, pricing and contributions have been reviewed. You can now create the estimate and link it to the enquiry.") + \
        overview([("calendar", "Estimate Type", "Client Estimate"), ("user", "Client", "Grace Nguyen (CLT-001458)"), ("layers", "Program", "Aged Care (SAH)"),
                  ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027 (13 weeks)")], chips) + \
        '<div class="g mt-s" style="--cols:0.72fr 1.9fr">%s%s</div>' % (
            checklist(["Client details reviewed and confirmed.", "Services, quantities and pricing added (3 services).",
                       "Client contribution applied based on personal circumstances (Part pensioner - indicative).", "Revenue, cost and margin reviewed.",
                       "Commercial terms (e.g. GST, estimate period) confirmed.", "All required information complete."]),
            card("Services &amp; Pricing Summary (3)", '<div class="esm">%s</div>' % svc_table(["n", "svc", "code", "cat", "prog", "unit", "qty", "freq", "rate", "crate", "camt", "cost", "rev", "gp", "m"],
                                                                head={"crate": "Client<br>Contribution<br>Rate (Incl. GST)<br>(Indicative)"}),
                 icon="box", hcls="plain", cls="sub")) + \
        '<div class="g mt-s" style="--cols:1fr 1fr 1fr">%s%s%s</div>' % (
            contrib(note="Indicative only – based on Part pensioner. Final amount subject to aged care assessment confirmation."), totals(),
            card("Estimate Record", '<dl class="wwb">%s</dl>' % "".join("<dt>%s</dt><dd>%s</dd>" % r for r in [
                ("Estimate Record", '<a class="lnk b" href="#">EST-004924</a> (draft)'), ("Enquiry", "ENQ-001379 (linked)"), ("Client", "Grace Nguyen (CLT-001458)"),
                ("Program", "Aged Care (SAH)"), ("Services", "3 services"), ("Status", "Draft (ready to finalise)")]), icon="file", hcls="plain", cls="sub"))
    footer = foot2(btn("Back to Review &amp; Price", X["R"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Finalise Estimate", X["D"], "primary", size="lg", icon_r="arrow-r"))
    side = [est_wf([WF_DONE[0], ("Services &amp; Pricing", "Services, quantities and pricing added."), ("Review &amp; Price", "Review estimate details, pricing and totals."),
                    WF_CLIENT[3]], 4),
            how(["Create the estimate using the reviewed details, pricing and client contribution.", "The estimate will be saved as Finalised and assigned an estimate record number.",
                 "It will be linked to the existing enquiry (ENQ-001379).", "You can view, download or share the estimate after creation."]),
            wwbc([("Estimate Type", "Client Estimate"), ("Estimate Record", "EST-004924 (Finalised)"), ("Linked Enquiry", "ENQ-001379 (linked)"), ("Status", "Finalised"),
                  ("Client", "Grace Nguyen (CLT-001458)"), ("Outputs", "Estimate PDF (optional) for sharing with the client.")])]
    return est_page("Start New Estimate — Finalise (Existing Client)", "Start New Estimate", "Start New Estimate",
                    "Confirm and create the estimate (and linked enquiry).", 4, steps_of(X), main, footer, side)


def x_done():
    ov = success("Your client estimate has been finalised and linked to the existing enquiry.", "Client Estimate", "EST-004923",
                 ["Grace Nguyen &nbsp;|&nbsp; Aged Care (SAH)", "01 Jan 2027 – 31 Mar 2027"], pill(ic("check") + " Finalised", "green", cls="lg"),
                 "Linked Enquiry", "ENQ-001379", ["Grace Nguyen", "Existing enquiry linked to EST-004923"], pill("Linked", "blue", cls="lg"),
                 [btn("View Linked Enquiry<br>(ENQ-001379)", HOME, icon="ext"), btn("View Estimate<br>(EST-004923)", EST_DASH, icon="ext"),
                  btn("Back to Estimates", EST_DASH, "primary", icon="arrow-l")], close=X["F"])
    return with_overlay(x_final(), ov).replace("<title>Start New Estimate — Finalise (Existing Client)", "<title>Client Estimate Successfully Finalised", 1)


# ---------------------------------------------------------------------------
# Add Services modal — identical in all four flows; drawn over the flow's Services & Pricing step
# ---------------------------------------------------------------------------
CATALOGUE = [("PC-001", "Personal Care", ("Personal Care", "green"), "Hour", "5.00", "Weekly", "260.00", "$60.00", "$3,900.00", "$4,680.00", "$780.00", "16.7%", True),
             ("DA-002", "Domestic Assistance", ("Domestic<br>Assistance", "pink"), "Hour", "3.00", "Weekly", "156.00", "$54.00", "$1,404.00", "$1,872.00", "$468.00", "18.2%", True),
             ("CA-003", "Community Access", ("Community<br>Access", "green"), "Hour", "2.00", "Weekly", "104.00", "$60.00", "$624.00", "$832.00", "$208.00", "18.2%", True),
             ("TR-001", "Transport – Community", ("Transport", "blue"), "Kilometre", "1.00", "Monthly", "12.00", "$1.20", "$14.40", "$18.00", "$3.60", "20.0%", False),
             ("HM-001", "Home Modifications", ("Home<br>Modifications", "yellow"), "Item", "1.00", "One-off", "1.00", "$450.00", "$450.00", "$600.00", "$150.00", "25.0%", False),
             ("EQ-001", "Equipment &amp; Consumables", ("Equipment", "purple"), "Item", "1.00", "Monthly", "12.00", "$25.00", "$300.00", "$360.00", "$60.00", "16.7%", False)]


def add_services(flow, bg):
    """flow: the flow's page dict; bg: the flow's Services & Pricing page (already built)."""
    filt = '<div class="asf">%s%s</div>' % ("".join(fld(l, sel_(v)) for l, v in [("Category", "All Categories"), ("Program", "All Programs"), ("Supplier", "All Suppliers"),
                                                                                  ("Unit", "All Units"), ("GST Code", "All GST Codes")]),
                                          btn("Reset", None, icon="refresh"))
    tabs = '<div class="row between"><div class="row">%s%s%s</div><div class="row">%s%s%s</div></div>' % (
        btn("All Services (256)", None, "primary", size="sm"), btn("Recent (10)", None, size="sm"), btn("Favourites (8)", None, size="sm"),
        btn("Add to Selected", None, icon="plus-circle", size="sm"), btn("Remove Selected", None, icon="trash", size="sm"), btn("Recalculate", None, icon="refresh", size="sm"))
    stepper = lambda v: '<span class="qstep"><i>%s</i><b>%s</b><i>%s</i></span>' % (ic("minus"), v, ic("plus"))
    head = ["Service<br>Code", "Service Name", "Category", "Program", "Unit", "Quantity", "Frequency", "Total<br>Units", "Service Rate<br>(Excl. GST)", "GST<br>Code",
            "Total Cost<br>(Excl. GST)", "Total Revenue<br>(Excl. GST)", "Gross Profit<br>(Excl. GST)", "Margin<br>%", ""]
    rows = "".join('<tr><td class="ck"><input type="checkbox"%s></td>%s</tr>' % (" checked" if on else "", "".join("<td>%s</td>" % c for c in [
        code, name, pill(cat[0], cat[1]), "Aged Care<br>(SAH)", unit, stepper(qty), sel_(freq), units, rate, "GST", cost, rev, gp, m, '<span class="dots3">%s</span>' % ic("more-v")]))
        for code, name, cat, unit, qty, freq, units, rate, cost, rev, gp, m, on in CATALOGUE)
    tbl = '<div class="tbl-wrap"><table class="tbl astbl"><thead><tr><th class="ck"><input type="checkbox"></th>%s</tr></thead><tbody>%s</tbody></table></div>' % (
        "".join("<th>%s</th>" % h for h in head), rows)
    pg = '<div class="row between"><small>Showing 1–6 of 256 services</small><div class="pager">%s</div><span></span></div>' % (
        '<a>%s</a><a class="on">1</a><a>2</a><a>3</a><a>4</a><a>5</a><a>…</a><a>43</a><a>%s</a>' % (ic("chev-l"), ic("chev-r")))
    inner = ('<div class="ovh">%s<div><h2>Add Services</h2><p>Search and select services from the service catalogue to add to this estimate.</p></div><a class="x" href="%s">%s</a></div>'
             '<div class="ovb stack">%s%s%s<div class="card astc">%s%s</div></div>'
             '<div class="ovf row between">%s<div class="row">%s%s</div></div>') % (
        '<span class="th2-ic lg">%s</span>' % ic("layers"), L(flow["S"]), ic("x"),
        inp("", "Search services by name, code, category or keyword (e.g. personal care, cleaning)...", icon="search"), filt, tabs, tbl, pg,
        btn("Add to Favourites", None, icon="star"), btn("Cancel", flow["S"]), btn("Add Selected Services (3)", flow["S"], "primary"))
    return with_overlay(bg, overlay(inner, "modal", "min(1240px, 64vw)")).replace("<title>", "<title>Add Services — ", 1)


# ---------------------------------------------------------------------------
# Commercial estimates — New Supplier (HealthEquip Pty Ltd) and Existing Supplier (Liam Carter / MedEquip)
# ---------------------------------------------------------------------------
C_SUB = "Start a commercial estimate, and optionally link it to an existing enquiry or create a new enquiry automatically."
WF_C1 = [("Start Details", "Choose estimate type, supplier and enquiry handling."), ("Services &amp; Pricing", "Select services, add quantities, and set pricing."),
         ("Review &amp; Price", "Review estimate details, pricing, and totals."), ("Finalise", "Confirm and create the estimate (and linked enquiry).")]
WF_C2 = [WF_C1[0], ("Services &amp; Pricing", "Select services, add quantities, pricing and client contribution."),
         ("Review &amp; Price", "Review estimate details, pricing, contribution and totals."), WF_C1[3]]
HOW_C1 = ["Search for an existing supplier or enquiry first.", "The system auto-links to a matching supplier if found.",
          "If no supplier is found, the system auto-creates a new supplier, with the estimate, enquiry and commercial details.",
          "Continue to Services &amp; Pricing to add items and complete the commercial estimate."]
HOW_C2 = ["Search and add services from the service catalogue.", "Set quantities, pricing and client contribution.",
          "Client contribution is based on the client's assessment (e.g. nil, part or full).", "Totals are calculated automatically (excl. and incl. GST).",
          "Review the estimate details and final price."]
HOW_C3 = ["Review all selected services and pricing.", "Check client contribution rates and amounts (based on client assessment).",
          "Confirm government funding, supplier costs, revenue and margin.", "Add review notes if required.", "Proceed to Finalise to create the estimate."]


def c_wf(cur, items=None):
    return est_wf(items or (WF_C1 if cur == 1 else WF_C2), cur, ticks=False)


def c_type_and_who(flow, existing):
    t = sect("layers", "Estimate Type", '<div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
        opt2("Client Estimate", "For a client, prospective client, or walk-in person.", "users", False, X["W"]),
        opt2("Commercial Estimate", "For a supplier, broker, referrer, or organisation.", "building", True, flow["W"])))
    w = sect("users", "Who is this estimate for?", '<div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
        opt2("Find Existing Supplier / Enquiry", "Search for an existing supplier, supplier enquiry<br>or commercial opportunity to use as the basis.", "search",
             existing, CE["W"]),
        opt2("New Supplier", "For creating a new supplier estimate<br>when no existing supplier record is found.", "user-plus", not existing, CN["W"])))
    return t + w


def c_start_new():
    det = sect("user", "New Supplier Details", '<div class="infobar">%sCreate a new supplier enquiry and estimate. A supplier profile will be created only when the enquiry is converted to a supplier.</div>' % ic("info") +
               hgrid2([("Legal Business Name", inp("HealthEquip Pty Ltd"), True), ("Trading Name", inp("HealthEquip"), False),
                       ("ABN", inp("12 345 678 901"), True), ("Business Role", sel_("Supplier"), True),
                       ("Contact Person", inp("James Wong"), True), ("Supplier Category", sel_("Equipment Supplier"), True),
                       ("Phone", inp("1300 446 778"), True), ("Position", inp("Business Development Manager"), False),
                       ("Business Address", ta("Level 4, 100 Market St, Sydney NSW 2000", h="58px"), True, 2), ("Email", inp("orders@healthequip.com.au"), True),
                       ("Program", sel_("Aged Care (SAH)"), True),
                       ("Enquiry Source", sel_("Website Enquiry"), True), ("Service Interest", sel_("Equipment Supply"), True)]) +
               '<div class="hgrid2 one"><label>Notes</label>%s</div>' % ta("New supplier enquiry for equipment supply, initial estimate for bulk procurement."))
    footer = foot2(btn("Back to Dashboard", EST_DASH, size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Services &amp; Pricing", CN["S"], "primary", size="lg", icon_r="arrow-r"))
    side = [c_wf(1), how(HOW_C1), wwbc([("Estimate Type", "Commercial Estimate"), ("Supplier", "HealthEquip Pty Ltd (new enquiry)"),
                                       ("Enquiry", "A new supplier enquiry will be created."), ("Category", "Equipment Supply")])]
    return est_page("Start New Estimate — New Supplier", "Start New Estimate", "Start New Estimate", C_SUB, 1, steps_of(CN), c_type_and_who(CN, False) + det,
                    footer, side, "390px")


def c_start_existing():
    res = [('<input type="radio" checked>', pill(ic("building") + " Supplier + Enquiry", "green", cls="round"), "SUP-003721<br>ENQ-001908",
            "<b>HealthEquip Pty Ltd</b><br><small>Assistive Technology Supply – Bulk Procurement</small>", "Equipment Supply", pill(ic("check-circle") + " Enquiry Open", "green"),
            "30 Nov 2026"),
           ('<input type="radio">', pill(ic("building") + " Supplier Only", "gray", cls="round"), "SUP-003721", "HealthEquip Pty Ltd", "Equipment Supply", "—", "30 Nov 2026"),
           ('<input type="radio">', pill(ic("link") + " Enquiry Only", "purple", cls="round"), "ENQ-001908", "HealthEquip Pty Ltd – Mobility Products", "Equipment Supply",
            pill(ic("check-circle") + " Enquiry Open", "green"), "28 Nov 2026")]
    find = sect("search", "Find Supplier / Supplier Enquiry", '<div class="row">%s%s<small class="muted" style="max-width:190px">Search by supplier name, ABN, email, Supplier ID or Enquiry ID.</small></div>' % (
        '<div style="flex:1">%s</div>' % inp("HealthEquip Pty Ltd", icon="search", icon_r="x"), btn("Search", None, "primary")) +
        table(["", "Match Type", "ID", "Supplier / Enquiry", "Category", "Status", "Updated On"], [list(r) for r in res], "v2t compact sel1"))
    sd = card("Supplier Details " + pill("(Selected)", "purple"), kv([("Supplier Name", "HealthEquip Pty Ltd"), ("ABN", "12 345 678 901"), ("Phone", "1300 446 778"),
                                                                    ("Email", "orders@healthequip.com.au"), ("Supplier Type", "Equipment Supplier"),
                                                                    ("Category", "Assistive Technology / Mobility")], k="120px"), icon="user", hcls="plain", cls="sub")
    ce = card("Commercial Enquiry " + pill("(Auto-linked)", "green"), kv([("Enquiry ID", '<a class="lnk u" href="%s">ENQ-001908</a>' % L(HOME)),
                                                                        ("Enquiry Name", "Assistive Technology Supply – Bulk Procurement"), ("Category", "Equipment Supply"),
                                                                        ("Status", pill(ic("check-circle") + " Enquiry Open", "green")), ("Updated On", "30 Nov 2026")], k="110px"),
              icon="link", acts=btn("Change", None, icon="pencil", size="xs"), hcls="plain", cls="sub")
    footer = foot2(btn("Back to Dashboard", EST_DASH, size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Services &amp; Pricing", CE["S"], "primary", size="lg", icon_r="arrow-r"))
    side = [c_wf(1), how(HOW_C1), wwbc([("Estimate Type", "Commercial Estimate"), ("Supplier", "HealthEquip Pty Ltd (SUP-003721)"), ("Enquiry", "ENQ-001908 (linked)"),
                                       ("Category", "Equipment Supply")])]
    return est_page("Start New Estimate — Existing Supplier", "Start New Estimate", "Start New Estimate", C_SUB, 1, steps_of(CE),
                    c_type_and_who(CE, True) + find + g("1fr 1fr", sd, ce), footer, side, "390px")


def c_client_bar(client, cid):
    return ctx([("user", "Linked Client", '<a class="lnk u" href="%s">%s (%s)</a>' % (L(CB_HOME), client, cid)), ("clipboard", "Client Situation", "Assessed – Part Contribution"),
                ("coins", "Contribution Basis", "Income &amp; Means Test (Approved)"), ("pie", "Contribution Range", "Varies by service (0% – 50%)")],
               btn("View Details", None, icon="ext", size="xs")).replace('class="card ctxs"', 'class="card ctxs soft"', 1)


C_SVC_COLS = ["n", "svc", "code", "cat", "prog", "unit", "qtys", "freqs", "units", "rate", "crate", "camt", "net", "cost", "rev", "gp", "m", "act2"]
C_HEAD = {"rate": '<span class="blue">Service Rate<br>(Excl. GST)<br><small>(from Pricing Book)</small></span>', "crate": "Client<br>Contribution<br>Rate",
          "camt": "Client<br>Contribution<br>Amount<br>(Excl. GST)", "net": '<span class="blue">Net Service Rate<br>(Claimable)<br>(Excl. GST)</span>', "qtys": "Qty"}


def c_services(flow, client, cid):
    ctl = '<div class="ectl c">%s%s%s</div>' % (
        '<div class="row">%s</div>' % fld("Estimate Period", sel_("01 Jan 2027 – 31 Mar 2027 &nbsp;(13 weeks)", icon="calendar"), req=True),
        '<div class="row">%s</div>' % fld("Pricing View", '<span class="radios"><span class="on"><i></i>Client Rate (Excl. GST)</span><span><i></i>Client Rate (Incl. GST)</span></span>'),
        '<div class="ccbox">%s<div><b>Client Contribution</b><small>Apply client contribution based on client situation</small></div><span class="toggle on"></span></div>' % ic("users"))
    head = '<div class="es-h">%s<b>Selected Services (3)</b><span class="sp"></span>%s%s%s</div>' % (
        ic("box"), btn("Add Services", flow["M"], "primary", icon="plus", size="sm"), btn("Remove Selected", None, icon="trash", size="sm"),
        btn("Recalculate", None, icon="refresh", size="sm"))
    notes = card("Service Notes", '<div class="tabox">Client contribution applied based on %s\'s assessment (Part Contribution).<ul><li>Personal Care: 50%%</li>'
                 '<li>Domestic Assistance: 25%%</li><li>Community Access: 0%%</li></ul>Pricing from Pricing Book v2.3 (effective 01 Jan 2027).</div>' % client,
                 icon="file", hcls="plain", cls="sub")
    main = sect("layers", "Services &amp; Pricing", '<p class="small es-sub">Select services, set quantities, pricing, client contribution, and estimate period. Totals are calculated automatically.</p>' +
                ctl + c_client_bar(client, cid)) + \
        '<div class="card esect">%s%s</div>' % (head, svc_table(C_SVC_COLS, check=True, desc=True, head=C_HEAD, tot_label="Total (3 services)")) + \
        '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (contrib(note=None, da="$643.50", thead=False), totals(), notes)
    footer = foot2(btn("Back to Start Details", flow["W"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Review &amp; Price", flow["R"], "primary", size="lg", icon_r="arrow-r"))
    side = [c_wf(2), how(HOW_C2), wwbc([("Estimate Type", "Commercial Estimate"), ("Supplier", "HealthEquip Pty Ltd"), ("Enquiry", "A new supplier enquiry will be created."),
                                       ("Services", "3 services (see list)"), ("Client Contribution", "Applied (see summary)"), ("Total (Incl. GST)", "$10,038.60")],
                                      hl=("Client Contribution",))]
    return est_page("Start New Estimate — Services & Pricing (%s)" % client, "Start New Estimate", "Start New Estimate", C_SUB, 2, steps_of(flow), main, footer, side)


C_REV_ROWS = [dict(SVC[0], cat=("Independence<br>(Part Contrib.)", "blue"), gov="$36.00", scost="$60.00"),
              dict(SVC[1], cat=("Daily Living<br>(Part Contrib.)", "purple"), gov="$49.50", scost="$54.00"),
              dict(SVC[2], cat=("Clinical<br>(No Contrib.)", "green"), gov="$72.00", scost="$60.00")]
C_REV_COLS = ["n", "svc", "code", "cat", "prog", "unit", "qtys", "freqs", "rate", "crate", "camt", "gov", "scost", "rev", "gp", "m", "act2"]
C_REV_HEAD = dict(C_HEAD, cat="Category<br>(Contribution)", crate="Client<br>Contribution<br>Rate", camt="Client<br>Contribution<br>Amount<br>(Excl. GST)",
                  gov="Government<br>(Excl. GST)", scost="Supplier<br>Cost<br>(Excl. GST)", rev="Total<br>Revenue<br>(Excl. GST)", gp="Gross<br>Profit<br>(Excl. GST)")


def c_review(flow, client, cid, supplier, version=False):
    cats = [("blue", "Independence (Personal Care)", "50%", "$1,170.00"), ("purple", "Daily Living (Domestic Assist.)", "25%", "$468.00"),
            ("green", "Clinical (Community Access)", "0%", "$0.00")]
    cbc = card("Client Contribution Summary <small>(by Category)</small>", (
        '<table class="tbl ctb"><thead><tr><th>Contribution Category</th><th>Assessed<br>Rate</th><th>Amount<br>(Excl. GST)</th></tr></thead><tbody>%s</tbody>'
        '<tfoot><tr><td colspan="2"><b>Total Client Contribution (Excl. GST)</b></td><td><b>$1,638.00</b></td></tr></tfoot></table>') % "".join(
        '<tr><td><span class="sq %s"></span>%s</td><td>%s</td><td>%s</td></tr>' % r for r in cats), icon="users", hcls="plain", cls="sub")
    tot = totals([("Total Cost (Excl. GST)", "$7,566.00"), ("Government Funding (Excl. GST)", "$6,754.80"), ("Client Contribution (Excl. GST)", "$1,638.00"),
                  ("Total Revenue (Excl. GST)", "$9,126.00"), ("<b>Gross Profit (Excl. GST)</b>", "<b>$1,560.00</b>"),
                  ('<span class="mg">Margin</span>', '<span class="mg">17.1%</span>'), ("GST (10%)", "$912.60")])
    notes = card("Review Notes", '<div class="tabox"><ul><li>Estimate reviewed for client %s (%s).</li><li>Client contribution based on approved means test assessment effective 01 Jan 2027.</li>'
                 '<li>Contribution rates applied by category:<br>– Independence (Personal Care): 50%%<br>– Daily Living (Domestic Assistance): 25%%<br>– Clinical (Community Access): 0%%</li>'
                 '<li>Pricing from Pricing Book v2.3.</li><li>No adjustments applied.</li></ul></div>' % (client, cid), icon="file", hcls="plain", cls="sub")
    over = ctx([("bars", "Estimate Type", "Commercial Estimate"), ("user", "Linked Client", '<a class="lnk u" href="%s">%s (%s)</a>' % (L(CB_HOME), client, cid)),
                ("clipboard", "Client Situation", "Assessed – Part Contribution"), ("coins", "Contribution Basis", "Income &amp; Means Test (Approved)"),
                ("calendar", "Assessment Effective", "01 Jan 2027")], btn("Edit", flow["S"], icon="pencil", size="sm"))
    chips = ('<span class="sp"></span><span class="vchip">%sEstimate v1.0 (Draft)</span><span class="vchip">%sLast updated: 02 Dec 2026, 10:24</span>' % (
        ic("file"), ic("clock"))) if version else ""
    rp = '<div class="card esect"><div class="es-h">%s<b>Review &amp; Price</b>%s</div><p class="small es-sub">Review the estimate details, service pricing, client contribution and totals before finalising.</p>%s</div>' % (
        ic("layers"), chips, ('<div class="es-h sm">%s<b>Estimate Overview</b></div>' % ic("bars") if version else "") + over.replace('class="card ctxs"', 'class="ctxs flat in"', 1))
    tools = ('<span class="sp"></span><span class="seg3"><span class="on">%sService View</span><span>%sProgram View</span></span><small class="pb">Pricing Basis: <b>Excl. GST</b> %s</small>' % (
        ic("list"), ic("grid"), ic("info"))) if version else ""
    svc = '<div class="card esect"><div class="es-h">%s<b>Estimate Review – Services (3)</b>%s</div>%s</div>' % (
        ic("box"), tools, svc_table(C_REV_COLS, check=True, desc=True, head=C_REV_HEAD, rows=C_REV_ROWS, tot_label="Total (3 services)",
                                    tot={"qtys": "130.00", "crate": "–", "camt": "$1,638.00", "gov": "$6,754.80", "scost": "$7,566.00", "rev": "$9,126.00", "gp": "$1,560.00",
                                         "m": "17.1%", "code": "", "cat": "", "prog": "", "unit": "", "freqs": "", "rate": ""}))
    main = rp + svc + '<div class="g mt-s" style="--cols:1.3fr 1fr 1.1fr">%s%s%s</div>' % (cbc, tot, notes)
    footer = foot2(btn("Back to Services &amp; Pricing", flow["S"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Next: Finalise", flow["F"], "primary", size="lg", icon_r="arrow-r"))
    side = [c_wf(3), how(HOW_C3), wwbc([("Estimate Type", "Commercial Estimate"), ("Linked Client", "%s (%s)" % (client, cid)), ("Supplier", supplier), ("Services", "3 services"),
                                       ("Client Contribution", "$1,638.00 (Excl. GST)"), ("Total (Incl. GST)", "$10,038.60")], hl=("Client Contribution",))]
    return est_page("Start New Estimate — Review & Price (%s)" % client, "Start New Estimate", "Start New Estimate", C_SUB, 3, steps_of(flow), main, footer, side)


def c_final(flow, over, checks, fin_first, creation, options, note, count, wf_last, how_items, wwb):
    ov = '<div class="card esect"><div class="es-h">%s<b>Estimate Overview</b></div><div class="row ovrow">%s%s</div></div>' % (
        ic("clipboard"), '<div class="ctxs flat in" style="flex:1">%s</div>' % "".join('<div>%s<span><small>%s</small>%s</span></div>' % (ic(i), k, v) for i, k, v in over),
        '<div class="totbox sm">%s<div><small>Total Estimate</small><b>$10,038.60</b></div></div>' % ic("coins"))
    chk = card("Final Review Checklist", '<p class="small" style="margin:0 0 6px">Confirm all key items are complete before finalising.</p><ul class="chkl">%s</ul>' % "".join(
        "<li>%s<span>%s</span></li>" % (ic("check-circle", "green"), t) for t in checks), icon="list-check", hcls="plain", cls="sub")
    fin = card("Financial Summary", '<p class="small" style="margin:0 0 6px">High-level financial summary for this estimate.</p><dl class="etot">%s</dl>'
               '<div class="etot-t"><b>Total (Incl. GST)</b><b>$10,038.60</b></div><div class="etot-m"><b>Margin</b><b>17.1%%</b></div>' % "".join(
                   "<dt>%s</dt><dd>%s</dd>" % r for r in [(fin_first, "$7,566.00"), ("Client Contribution (Excl. GST)", "$1,638.00"),
                                                          ("Government Funding (Excl. GST)", "$5,748.00"), ("GST (10%)", "$912.60")]), icon="coins", hcls="plain", cls="sub")
    cre = card("Creation Summary", '<p class="small" style="margin:0 0 6px">What will be created when you finalise.</p><dl class="crs">%s</dl>' % "".join(
        "<dt>%s%s</dt><dd>%s</dd>" % (ic(i), k, v) for i, k, v in creation), icon="file", hcls="plain", cls="sub")
    opts = card("Finalise Options", '<p class="small" style="margin:0 0 8px">Set final options for creating the estimate.</p><div class="hgrid2 one">%s</div><div class="cbxs">%s</div>' % (
        '<label>Estimate Status <span class="req">*</span></label><div>%s</div>' % sel_("Finalised"), "".join(cbx(t, True) for t in options)), icon="settings", hcls="plain", cls="sub")
    nts = card("Notes / Final Comments", '<p class="small" style="margin:0 0 8px">Add any internal notes or final comments before finalising (optional).</p>%s' % ta(note, count=count, h="74px"),
               icon="chat", hcls="plain", cls="sub")
    main = ready_banner("All required details have been completed and the estimate can now be created.", "Estimate is ready to finalise.") + ov + \
        '<div class="g mt-s" style="--cols:1fr 1fr 1fr">%s%s%s</div>' % (chk, fin, cre) + '<div class="g mt-s" style="--cols:1fr 1.4fr">%s%s</div>' % (opts, nts)
    footer = foot2(btn("Back to Review &amp; Price", flow["R"], size="lg", icon="arrow-l"), btn("Save as Draft", None, size="lg", icon="save"),
                   btn("Finalise Estimate", flow["D"], "primary", size="lg", icon_r="arrow-r"))
    side = [c_wf(4, [WF_C2[0], WF_C2[1], ("Review &amp; Price", "Review estimate details, pricing, contribution and totals."), ("Finalise", wf_last)]), how(how_items), wwbc(wwb)]
    return est_page("Finalise Estimate", "Finalise Estimate", "Finalise Estimate", "Confirm the estimate details, complete the final review, and create the estimate record.",
                    4, steps_of(flow), main, footer, side)


def cn_final():
    return c_final(CN, [("calendar", "Estimate Type", "Commercial Estimate"), ("user", "Client / Supplier", "HealthEquip Pty Ltd<br>(new supplier)"),
                        ("layers", "Program", "Aged Care (SAH)"), ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027"),
                        ("link", "Linked Enquiry", "New supplier enquiry<br>will be created")],
                   ["Supplier selected and confirmed", "Services reviewed and finalised", "Pricing confirmed (rates, quantities and totals)",
                    "Client contribution assessed and recorded if applicable", "Funding allocation checked and applied", "New supplier enquiry will be auto-created on finalise"],
                   "Subtotal (Excl. GST)",
                   [("file", "Estimate Record:", "Create estimate (EST-004921)"), ("link", "Linked Enquiry:", "Create new supplier enquiry automatically"),
                    ("layers", "Estimate Status:", pill(ic("check-circle") + " Finalised", "green")), ("user", "Client / Supplier:", "HealthEquip Pty Ltd (new supplier)"),
                    ("layers", "Follow-up Outputs:", '<ul class="bul">%s</ul>' % "".join("<li>%s</li>" % t for t in [
                        "Generate estimate PDF", "Option to send to supplier later", "Create follow-up task"]))],
                   ["Create new supplier enquiry automatically", "Generate Estimate PDF after creation", "Send to Supplier later",
                    "Create follow-up task (e.g. confirm with supplier)"],
                   "Estimate reviewed and approved. Commercial services and pricing aligned to supplier discussion. Ready to finalise and create the supplier enquiry.",
                   "134 / 1,000", "Confirm and create the estimate (and new enquiry).",
                   ["Confirm the final estimate details and supplier information.", "Review the checklist and financial summary.",
                    "Set final options (create the estimate, create a new supplier enquiry, PDF and follow-up task).",
                    "Finalise to create the estimate record and new related enquiry automatically."],
                   [("Estimate Record", "EST-004921 (new)"), ("Linked Enquiry", "New supplier enquiry (new)"), ("Status", "Finalised"),
                    ("Client / Supplier", "HealthEquip Pty Ltd (new supplier)"), ("Outputs", "Estimate PDF, optional supplier send, follow-up task.")])


def ce_final():
    return c_final(CE, [("calendar", "Estimate Type", "Commercial Estimate"), ("user", "Client", '<a class="lnk u" href="%s">Liam Carter (CL-00731)</a>' % L(CB_HOME)),
                        ("building", "Supplier", "MedEquip Solutions Pty Ltd<br>(SUP-004372)"), ("layers", "Program", "Aged Care (SAH)"),
                        ("calendar", "Estimate Period", "01 Jan 2027 – 31 Mar 2027<br>(13 weeks)"),
                        ("link", "Linked Enquiry", '<a class="lnk u" href="%s">ENQ-001948</a>' % L(HOME))],
                   ["Client details and supplier confirmed", "Services reviewed and finalised (3 services)", "Pricing confirmed (rates, quantities and totals)",
                    "Client contribution assessed and recorded (based on Liam Carter's assessment)", "Funding (government) allocation confirmed",
                    "Linked to existing enquiry (ENQ-001948)"],
                   "Total Cost (Excl. GST)",
                   [("file", "Estimate Record:", "Create estimate (EST-004923)"), ("link", "Linked Enquiry:", "Link to existing enquiry (ENQ-001948)"),
                    ("layers", "Estimate Status:", pill(ic("check-circle") + " Finalised", "green")), ("user", "Client:", "Liam Carter (CL-00731)"),
                    ("building", "Supplier:", "MedEquip Solutions Pty Ltd (SUP-004372)"),
                    ("layers", "Follow-up Outputs:", '<ul class="bul">%s</ul>' % "".join("<li>%s</li>" % t for t in ["Generate estimate PDF", "Create follow-up task"]))],
                   ["Generate estimate PDF after creation", "Create follow-up task (e.g. supplier confirmation)", "Notify supplier (send estimate PDF)",
                    "Add internal note to estimate record"],
                   "Commercial estimate finalised for Liam Carter (CL-00731) linked to ENQ-001948. Based on 3 services (Personal Care, Domestic Assistance, Community Access). "
                   "Pricing and client contribution confirmed. Ready to create estimate and notify supplier.",
                   "185 / 1,000", "Confirm and create the estimate (and linked enquiry).",
                   ["Confirm the final estimate details and supplier information.", "Review the checklist and financial summary.",
                    "Set final options (create the estimate, generate PDF, notify supplier).", "Finalise to create the estimate record linked to the enquiry (ENQ-001948)."],
                   [("Estimate Record", "EST-004923"), ("Linked Enquiry", "ENQ-001948 (existing)"), ("Status", "Finalised"), ("Client", "Liam Carter (CL-00731)"),
                    ("Supplier", "MedEquip Solutions Pty Ltd (SUP-004372)"), ("Outputs", "Estimate PDF, notify supplier, follow-up task")])


def cn_done():
    ov = success("Your commercial estimate and new supplier enquiry have been created and linked.", "Commercial Estimate", "EST-004921",
                 ["HealthEquip Pty Ltd &nbsp;|&nbsp; Aged Care (SAH)", "01 Jan 2027 – 31 Mar 2027"], pill(ic("check") + " Finalised", "green", cls="lg"),
                 "New Supplier Enquiry", "ENQ-001360", ["HealthEquip Pty Ltd", "Automatically created and linked to EST-004921"], pill("New", "blue", cls="lg"),
                 [btn("View New Enquiry<br>(ENQ-001360)", HOME, icon="ext"), btn("View Estimate<br>(EST-004921)", EST_DASH, icon="ext"),
                  btn("Back to Estimates", EST_DASH, "primary", icon="arrow-l")], close=CN["F"],
                 fin=[("Total Revenue", "$9,126.00", ""), ("Total Cost (Supplier)", "$7,566.00", ""), ("Gross Profit", "$1,560.00", "green"), ("Gross Margin", "17.1%", "green")])
    return with_overlay(cn_final(), ov).replace("<title>Finalise Estimate", "<title>Estimate Finalised Successfully — New Supplier", 1)


def ce_done():
    ov = success("The commercial estimate has been created and linked to the existing enquiry.", "Commercial Estimate", "EST-004923",
                 ["Liam Carter (CL-00731) &nbsp;|&nbsp; Aged Care (SAH)", "01 Jan 2027 – 31 Mar 2027 (13 weeks)"], pill(ic("check") + " Finalised", "green", cls="lg"),
                 "Linked Enquiry", "ENQ-001948", ["This estimate has been linked to the existing enquiry."], pill(ic("link") + " Linked", "blue", cls="lg"),
                 [btn("View Enquiry<br>(ENQ-001948)", HOME, icon="ext"), btn("View Estimate<br>(EST-004923)", EST_DASH, icon="ext"),
                  btn("Back to Estimates", EST_DASH, "primary", icon="arrow-l")], close=CE["F"], fin_title="Estimate Summary (Incl. GST)",
                 fin=[("Total Cost (Excl. GST)", "$7,566.00", ""), ("GST (10%)", "$912.60", ""), ("Total Estimate (Incl. GST)", "$10,038.60", "green"),
                      ("Gross Margin", "17.1%", "green")])
    return with_overlay(ce_final(), ov).replace("<title>Finalise Estimate", "<title>Estimate Finalised Successfully — Existing Supplier", 1)


# ---------------------------------------------------------------------------
# Estimates Dashboard
# ---------------------------------------------------------------------------
def estimates_dashboard():
    stats = [("layers", "blue", "Total Estimates", "142", "+12 (9%)", "vs. previous 30 days"), ("file", "yellow", "Draft", "38", "+6 (19%)", ""),
             ("send", "sky", "Sent", "44", "+4 (10%)", ""), ("check-circle", "green", "Approved", "37", "+2 (6%)", ""),
             ("link", "purple", "Linked Enquiries", "106", "+11 (12%)", "")]
    st = '<div class="dstats">%s</div>' % "".join(
        '<div class="dst %s">%s<div><small>%s</small><b>%s</b><span class="up">%s %s</span>%s</div></div>' % (
            c, ic(i), t, v, ic("arrow-r"), d, '<em>%s</em>' % s if s else "") for i, c, t, v, d, s in stats)
    tabs = '<div class="dtabs">%s%s%s</div>' % (
        '<a class="on" href="%s">%sAll Records (247)</a>' % (L(EST_DASH), ic("layers")), '<a href="%s">%sEstimates (142)</a>' % (L(EST_LIST), ic("calc")),
        '<a href="%s">%sEnquiries (105)</a>' % (L(HOME), ic("clipboard")))
    est = lambda: pill(ic("calc") + " Estimate", "blue")
    enq = lambda: pill(ic("clipboard") + " Enquiry", "purple")
    stp = {"Approved": ("green", "check-circle"), "In Progress": ("blue", "refresh"), "Sent": ("blue", "send"), "Assigned": ("purple", "user"),
           "Draft": ("orange", "file"), "Waiting": ("orange", "clock")}
    rows = [("EST-000586", est, "Grace Nguyen", "Aged Care (SAH)", "Home Modifications – Bathroom", "Approved", "30 Nov 2026", X["R"]),
            ("ENQ-001379", enq, "Grace Nguyen", "Aged Care (SAH)", "Service Interest / Funding", "In Progress", "30 Nov 2026", HOME),
            ("EST-000585", est, "ABC Care Pty Ltd", "NDIS", "Assistive Tech Package – Event", "Sent", "29 Nov 2026", CE["R"]),
            ("ENQ-001361", enq, "ABC Care Pty Ltd", "NDIS", "Equipment / Quotation", "Assigned", "29 Nov 2026", HOME),
            ("EST-000584", est, "Jordan Lee", "Aged Care (SAH)", "In-home Support – Walk-in", "Draft", "28 Nov 2026", X["S"]),
            ("EST-000583", est, "Hiam Labban", "NDIS", "Mobility Equipment – Convention", "Approved", "27 Nov 2026", X["R"]),
            ("ENQ-001354", enq, "Hiam Labban", "NDIS", "Funding / Service Interest", "Waiting", "27 Nov 2026", HOME),
            ("EST-000582", est, "Sunrise Community Care", "Aged Care (SAH)", "Community Access Program", "Draft", "27 Nov 2026", CN["S"])]
    body = [[r[0], r[1](), r[2], r[3], r[4], pill(ic(stp[r[5]][1]) + " " + r[5], stp[r[5]][0]), r[6], '<span class="blue b">•••</span>'] for r in rows]
    tbl = table(["Ref No.", "Type", "Name / Organisation", "Program", "Subject / %s" % REASON, "Status", "Updated On", "Actions"], body, "v2t dtbl",
                hrefs=[r[7] for r in rows])
    search = '<div class="dsearch">%s%s</div>' % (inp("", "Search by client name, enquiry number, estimate number, organisation or contact...", icon="search"),
                                                  btn("Search", None, "primary", size="lg"))
    left = page_head("Estimates Dashboard", "Search, view and manage estimates and related enquiries in one place.", "calc") + search + st + \
        '<div class="card dcard">%s%s</div>' % (tabs, tbl)
    qa = card("Quick Actions", '<div class="stack qa2">%s%s%s</div>' % (btn("Start New Estimate", N["W"], icon="plus", size="lg"), btn("View All Estimates", EST_LIST, icon="list", size="lg"),
                                                                       btn("View All Enquiries", HOME, icon="clipboard", size="lg")), icon="bolt", color="yellow", hcls="plain", cls="side")
    wf = card("Workflow at a Glance", '<ol class="ewf glance">%s</ol>' % "".join(
        '<li><i>%d</i><div><b>%s</b><small>%s</small></div></li>' % (n, t, s) for n, t, s in [
            (1, "Search", "Find an existing client, enquiry or estimate."), (2, '<a href="%s">Start Estimate</a>' % L(N["W"]), "Create a client or commercial estimate."),
            (3, "Link or Create Enquiry", "Link to an existing enquiry or automatically create a new enquiry."),
            (4, "Review &amp; Finalise", "Confirm services, pricing and funding, then save and share.")]), icon="layers", hcls="plain", cls="side")
    right = '<a class="btn primary bigbtn" href="%s">%sStart New Estimate</a>' % (L(N["W"]), ic("plus")) + qa + wf
    return app3("Estimates Dashboard", '<div class="g v2grid" style="--cols:minmax(0,1fr) 360px"><div class="gc">%s</div><div class="gc stack">%s</div></div>' % (left, right))
