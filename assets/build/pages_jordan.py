"""Jordan Lee — new client enquiry ENQ-2026-0048 (New Client folder, also copied into other folders).

Every builder takes `nav`, a dict of where this folder's tabs and actions go, so the same screen
links to its own folder's siblings wherever it was copied.
"""
from lib import *

SRC = "Search clients, enquiries, services, documents..."


def nav_get(nav, key):
    return nav.get(key)


def jordan_header(nav, calc=True, book=True):
    acts = btn("Log Interaction", nav["log"], icon="phone")
    if book:
        acts += btn("Book Appointment", nav["appointments"], icon="calendar")
    if calc:
        acts += btn("Open Calculator", CALC, icon="calc")
    acts += menu_btn("More Actions", [
        ("user-plus", "Assign enquiry", nav.get("assign")),
        ("chat", "Log interaction", nav.get("log")),
        ("edit", "Add internal note", nav.get("notes_add")),
        ("calc", "Open calculator", CALC),
        None,
        ("check-circle", "Convert enquiry to client", nav.get("convert")),
        ("x-circle", "Mark as not proceeding", None),
    ], kind="primary")
    meta = "".join('<div><span>%s</span><b>%s</b></div>' % (k, v) for k, v in [
        ("Enquiry ID", "ENQ-2026-0048"), ("Created", "23 Sep 2026&nbsp; 10:15am"), ("Source", "Website (Calculator)"),
        ("Channel", "Online"), ("Program Interest", "Support at Home"), ("Location", "Sydney NSW"),
        ("Assigned To", "<b>Unassigned</b>")])
    return crumbs([("Enquiries", HOME), ("ENQ-2026-0048", None)]) + (
            '<div class="eh">%s<div class="eh-main"><div class="eh-title"><h1>Jordan Lee</h1>%s</div>'
            '<div class="eh-sub">New Client / Services %s</div><div class="meta">%s</div></div><div class="eh-acts">%s</div></div>') % (
        av("JL", "xl"), pill("New", "blue", "circle", "round lg"), ic("handshake", "green"), meta, acts)


def jordan_stepper(nav, variant=1):
    common = [
        ("cur", "New", "Enquiry received<br>23 Sep 2026", nav.get("overview")),
        ("todo", "Assigned", "Assign to team", nav.get("assign")),
        ("todo", "Contacted", "Initial contact made", nav.get("interactions")),
        ("todo", "In Progress", "Discuss needs", None),
    ]
    if variant == 1:
        rest = [("todo", "Estimate Prepared", "Estimate ready", nav.get("estimates")),
                ("todo", "Awaiting Response", "Waiting for client", None),
                ("ok", "Successful", "Converted to client", nav.get("convert")),
                ("no", "Not Proceeding", "Closed", None)]
    else:
        rest = [("done", "Estimate Prepared", "In progress", nav.get("estimates")),
                ("todo", "Awaiting Response", "Waiting for client", None),
                ("todo", "Converted", "Converted to client", nav.get("convert")),
                ("todo", "Closed", "Closed", None)]
    return estep(common + rest)


def jordan_tabs(nav, active, variant=1):
    return tabs([
        ("Overview", "5/9", nav.get("overview")),
        ("Interactions", "1/3", nav.get("interactions")),
        ("Appointments", "0/2", nav.get("appointments")),
        ("Estimates", "0/3" if variant == 1 else "4/6", nav.get("estimates")),
        ("Documents", "1/4", nav.get("documents")),
        ("Internal Notes", "1/2", nav.get("notes")),
        ("History", "", nav.get("history")),
    ], active)


def next_action_card():
    return card("Next Action", kv([("Action", "<b>Initial call</b>"), ("Due Date", "<b>24 Sep 2026</b>"),
                                   ("Preferred Time", "<b>10am – 12pm</b>"),
                                   ("Notes", "Call to understand needs and discuss Support at Home services.")], k="100px"),
                icon="calendar", acts=btn("Edit", None, size="xs", icon="pencil"))


def quick_actions(nav, items=None):
    items = items or [("phone", "Log Interaction", nav.get("log")), ("calendar", "Book Appointment", nav.get("appointments")),
                      ("mail", "Send Email", None), ("chat", "Send SMS", None)]
    grid = "".join(btn(lab, tgt, icon=i, size="sm") for i, lab, tgt in items)
    return card("Quick Actions", '<div class="g tight" style="--cols:1fr 1fr">%s</div><div class="mt-s">%s</div>' % (
        grid, menu_btn("More Actions", [("user-plus", "Assign enquiry", nav.get("assign")),
                                        ("edit", "Add internal note", nav.get("notes_add")),
                                        ("check-circle", "Convert enquiry to client", nav.get("convert"))], size="sm")),
                icon="bolt")


def body_with_side(main, side, cols="minmax(0,1fr) 300px"):
    return g(cols, '<div class="stack">%s</div>' % main, '<div class="stack">%s</div>' % side)


# ---------------------------------------------------------------------------
def overview(nav):
    person = card("Person Details", kv_cols([
        ("Name", "Jordan Lee"), ("Preferred Name", "—"), ("Date of Birth", "12/03/1994 (32)"), ("Gender", "Male"),
        ("Primary Language", "English"), ("Interpreter Required", "No"),
        ("Mobile", '<span class="blue">%s</span> 0412 345 678' % ic("phone")),
        ("Email", '<span class="blue">%s</span> jordan.lee@email.com' % ic("mail"))], n=2) +
        '<div class="kv-cols mt" style="--n:1"><div><span>Address</span><b><span class="blue">%s</span> 12 Example Street, Sydney NSW 2000</b></div>'
        '<div><span>Preferred Contact Method</span><b><span class="blue">%s</span> Phone</b></div>'
        '<div><span>Preferred Contact Time</span><b><span class="blue">%s</span> Weekdays, 10am – 12pm</b></div></div>' % (
            ic("pin"), ic("phone"), ic("clock")),
        icon="user", acts=btn("Edit", None, size="xs", icon="pencil"))
    situation = card("Current Situation", kv_cols([
        ("Living Situation", "Living at home"), ("Current Services Provider", "None"),
        ("Currently Receiving Services?", "No"), ("", ""),
        ("Reason for Enquiry", "Interested in home support services."), ("", ""),
        ("Immediate Concerns", "Mobility around the house and transport to appointments."), ("", ""),
        ("Hospital Discharge / Transition", "No"), ("Desired Start Date", "Within 3 months"),
        ("Funding Status (if known)", "Not sure"), ("Plan / Assessment Info", "No assessment yet"),
        ("Additional Notes", "Saw our Google ad and looking for options and pricing.")], n=2),
        icon="heart", acts=btn("Edit", None, size="xs", icon="pencil"))
    interests = card("Program &amp; Service Interests", kv_cols([("Primary Program Interest", "Support at Home (SAH)")], n=1) +
                     '<div class="mt"><span class="muted small">Service / Support Interests</span><div class="chips mt-s">%s</div></div>' % "".join(
                         pill(t, "blue", i) for i, t in [("filter", "Personal Care"), ("clock", "Transport"),
                                                         ("home", "Domestic Assistance"), ("building", "Home Modifications")]) +
                     kv_cols([("Expected Timeframe", "Within 3 months"), ("How did they hear about us?", "Saw our Google ad.")], n=1).replace('class="kv-cols"', 'class="kv-cols mt"'),
                     icon="list", acts=btn("Edit", None, size="xs", icon="pencil"))
    recent = card("Recent Interactions", '<ul class="tl">%s</ul>' % "".join(
        '<li>%s<div><small>%s</small><b>%s</b><small>%s</small></div></li>' % (ib(i, c), w, t, s) for i, c, w, t, s in [
            ("globe", "", "23 Sep 2026, 10:15am", "Website enquiry received", "Source: Website (Calculator)"),
            ("clipboard", "gray", "23 Sep 2026, 10:20am", "Added to intake queue", "By: System"),
            ("settings", "gray", "23 Sep 2026, 10:22am", "Auto-check for existing clients", "No exact match found")]),
        icon="chat", acts=a("View all", nav.get("interactions"), "lnk small"))
    appts = card("Upcoming Appointments", '<div class="empty">%s<b>No appointments yet</b>Book an appointment or add a preferred time to contact this person.</div>' % ic("calendar"),
                 icon="calendar", acts=btn("Book Appointment", nav.get("appointments"), icon="plus", size="xs"))
    linked = card("Linked Records", (
        '<div class="small b">Calculator</div><div class="row mt-s"><span class="muted small">%s No calculator yet</span><span class="sp"></span>%s</div>'
        '<div class="small b mt">Estimates</div><div class="row mt-s"><span class="muted small">%s No estimates yet</span></div>'
        '<div class="small b mt">Documents</div><div class="row mt-s"><span class="muted small">%s 1 document</span><span class="sp"></span>%s</div>') % (
        ic("calc"), btn("Start Calculator", CALC, size="xs"), ic("file"), ic("file"), btn("View Documents (1)", nav.get("documents"), size="xs")),
        icon="link")
    notes = card("Internal Notes <small>(staff only)</small>",
                 '<div class="row">%s<b class="small">Sarah Chen</b><span class="muted small">23 Sep 2026, 10:22am</span><span class="small" style="margin-left:24px">New enquiry from website calculator. Interested in home support services. Prefers phone contact. Added to intake queue.</span></div>' % av("SC", "sm slate"),
                 icon="file", acts=btn("Add Note", nav.get("notes_add"), icon="plus", size="xs") + btn("", None, size="xs", icon="more"))
    main = jordan_stepper(nav, 1) + jordan_tabs(nav, "Overview") + g("1fr 1fr 1fr", person, situation, interests) + g("1fr 1fr 1fr", recent, appts, linked) + notes
    side = [
        card("Enquiry Checklist (5/9)", checklist([
            ("done", "Contact details captured"), ("done", "Existing client check completed"), ("done", "Current situation recorded"),
            ("done", "Program interest identified"), ("done", "Preferred contact time recorded"), ("prog", "Initial contact made"),
            ("empty", "Appointment booked (if required)"), ("empty", "Estimate prepared (if required)"), ("empty", "Manager review and assignment")], "plain"),
            icon="list-check", acts=ic("chev-d")),
        next_action_card(),
        card("Possible Existing Client Match", callout("No exact match found", "This appears to be a new person.", "ok", "check-circle") +
             '<div class="mt">%s</div>' % btn("Search Again", NEWENQ, icon="search", size="sm", kind="block"),
             icon="search", acts=a("View all", None, "lnk small")),
        quick_actions(nav, [("chat", "Log Interaction", nav.get("log")), ("calendar", "Book Appointment", nav.get("appointments")),
                            ("calc", "Open Calculator", CALC), ("edit", "Create Document", None)]),
    ]
    return shell("Jordan Lee — Overview", jordan_header(nav) + body_with_side(main, "".join(side)), "", "enq", "SC", SRC)


def interactions(nav):
    items = [
        ("settings", "gray", "23 Sep 2026<br>10:22am", "Auto-check for existing clients", "System",
         "Checked against client database using name, phone and email.<br>No exact match found.", "View Search Details", "By: System"),
        ("plus-circle", "gray", "23 Sep 2026<br>10:20am", "Added to intake queue", "System", "Enquiry automatically added to Intake queue.", "", "By: System"),
        ("globe", "", "23 Sep 2026<br>10:15am", "Website enquiry received", "Website", "Submitted via website calculator.<br>Form: New Client Enquiry", "View Submission Details", "By: Website"),
    ]
    rows = "".join(
        '<div class="g" style="--cols:100px 1fr;margin-bottom:10px"><div class="muted small">%s</div><div class="card"><div class="card-b row top">%s'
        '<div style="flex:1"><div class="row"><b>%s</b>%s</div><div class="small mt-s">%s</div>%s</div>'
        '<div class="right">%s<div class="muted small mt-s">%s</div></div>%s</div></div></div>' % (
            when, ib(i, c), t, pill(tag, "gray"), d, ('<a class="lnk small u" href="#">%s</a>' % lk) if lk else "",
            status("Completed", ""), by, btn("", None, kind="ghost", size="xs", icon="more"))
        for i, c, when, t, tag, d, lk, by in items)
    head = card("Interactions", "", icon="chat", sub="Record and view all communications with this person.",
                acts=menu_btn("Log Interaction", [("phone", "Phone call", nav.get("log")), ("mail", "Email", nav.get("log")),
                                                  ("chat", "SMS", nav.get("log")), ("calendar", "Meeting", nav.get("log")),
                                                  ("file", "Note", nav.get("log"))], kind="primary", icon="plus") +
                menu_btn("Interaction Templates", [("file", "Initial contact script", None), ("mail", "Information pack email", None)]),
                bcls="flush")
    filt = '<div class="row wrap">%s<span class="sp"></span><span class="small">Show:</span>%s<label class="search boxed" style="width:190px">%s<input placeholder="Search interactions..."></label></div>' % (
        chips([(None, "All Interactions", ""), ("phone", "Calls", ""), ("mail", "Emails", ""), ("chat", "SMS", ""),
               ("calendar", "Meetings", ""), ("file", "Notes", ""), ("chat", "System", "")], "All Interactions"), sel_("All", w="90px"), ic("search"))
    empty = '<div class="empty">%s<b>No staff interactions yet</b>Log a call, email, meeting or note to continue the conversation.<div class="mt">%s</div></div>' % (
        ic("chat"), btn("Log Interaction", nav.get("log"), icon="plus"))
    main = head + filt + '<div>%s</div>' % rows + empty
    side = [
        card("Interactions Checklist (1/3)", checklist([
            ("done", "Enquiry received (system)"), ("done", "Added to intake queue (system)"), ("done", "Existing client check completed (system)"),
            ("empty", "Initial contact attempted"), ("empty", "Successfully contacted"), ("empty", "Needs and requirements discussed"),
            ("empty", "Follow-up scheduled (if required)")], "plain"), icon="list-check", acts=ic("chev-d")),
        card("Recent Interaction Summary", '<div class="g tight center" style="--cols:repeat(5,1fr)">%s</div>' % "".join(
            '<div><span class="blue">%s</span> <b>0</b><div class="small">%s</div></div>' % (ic(i), l_) for i, l_ in
            [("phone", "Calls"), ("mail", "Emails"), ("chat", "SMS"), ("calendar", "Meetings"), ("file", "Notes")]), icon="chart-box"),
        next_action_card(),
        quick_actions(nav),
    ]
    content = jordan_header(nav) + jordan_stepper(nav, 1) + jordan_tabs(nav, "Interactions") + body_with_side('<div class="stack">%s</div>' % main, "".join(side))
    return shell("Jordan Lee — Interactions", content, "", "enq", "SC", SRC)


def appointments(nav):
    slots = [("Wed", "24 Sep", ["10:00am", "11:00am", "2:00pm"]), ("Thu", "25 Sep", ["10:00am", "11:00am", "1:00pm"]),
             ("Fri", "26 Sep", ["10:00am", "11:30am", "2:00pm"]), ("Mon", "29 Sep", ["10:00am", "11:00am", "2:30pm"]),
             ("Tue", "30 Sep", ["10:00am", "11:00am", "1:00pm"])]
    slot_html = '<div class="g tight" style="--cols:repeat(5,1fr)">%s</div>' % "".join(
        '<div class="card center"><div class="card-b"><b>%s<br>%s</b>%s</div></div>' % (
            d, dt, "".join('<div class="mt-s"><span class="btn sm gray block">%s</span></div>' % t for t in ts)) for d, dt, ts in slots)
    types = "".join('<div class="row" style="padding:7px 0;border-bottom:1px solid var(--line-soft)">%s<div><b class="small">%s</b><div class="muted xs">%s</div></div></div>' % (
        ib(i, "gray" if n else ""), t, s) for n, (i, t, s) in enumerate([
            ("calendar", "Initial Consultation", "Discuss needs and services"), ("home", "Home Visit", "Meet at client's home"),
            ("video", "Video Call", "Online meeting (Teams/Zoom)"), ("phone", "Phone Call", "Quick discussion"),
            ("chat", "Other", "Custom appointment type")]))
    main = (card("Appointments", "", icon="calendar", sub="Schedule and manage appointments with this person.",
                 acts=btn("Book Appointment", None, kind="primary", icon="plus") + menu_btn("View Calendar", [("calendar", "Team calendar", None)], icon="calendar"), bcls="flush") +
            '<div class="row">%s<span class="sp"></span><span class="small">Show:</span>%s</div>' % (
                chips([(None, "All Appointments (0)", ""), ("clock", "Upcoming (0)", ""), ("check-circle", "Completed (0)", ""), ("x-circle", "Cancelled (0)", "")], "All Appointments (0)"),
                sel_("All", w="130px")) +
            '<div class="empty" style="padding:40px">%s<b>No appointments yet</b>Book an appointment to meet, call or visit this person.<div class="mt">%s</div></div>' % (
                ic("calendar"), btn("Book Appointment", None, icon="plus")) +
            g("minmax(0,1.6fr) minmax(0,1fr)",
              card("Suggested Time Slots", slot_html, icon="clock", sub="Based on preferred time and team availability.", acts=btn("View Full Calendar", None, size="sm")),
              card("Appointment Type", types, icon="user")))
    side = [
        card("Appointment Checklist (0/4)", checklist([("empty", "Appointment required?"), ("empty", "Appointment booked"),
                                                        ("empty", "Confirmation recorded"), ("empty", "Appointment completed")], "plain"), icon="calendar", acts=ic("chev-d")),
        card("Next Appointment", '<div class="muted">—</div><div class="small">No appointment scheduled</div><div class="mt">%s</div>' % btn("Book Appointment", None, icon="plus", size="sm", kind="block"), icon="calendar"),
        card("Appointment Preferences", kv([("Preferred Contact Method", "<b>Phone</b>"), ("Preferred Days", "<b>Weekdays</b>"),
                                            ("Preferred Time", "<b>10am – 12pm</b>"), ("Location Preference", "<b>Client home</b>"),
                                            ("Notes", "Prefers phone contact and is available weekdays 10am – 12pm.")], k="140px"),
             icon="user", acts=btn("Edit", None, size="xs", icon="pencil")),
        quick_actions(nav, [("calendar", "Book Appointment", None), ("mail", "Send Invite", None),
                            ("calendar", "Add to Calendar", None), ("phone", "Log Interaction", nav.get("log"))]),
    ]
    content = jordan_header(nav, book=False) + jordan_stepper(nav, 1) + jordan_tabs(nav, "Appointments") + body_with_side('<div class="stack">%s</div>' % main, "".join(side))
    return shell("Jordan Lee — Appointments", content, "", "enq", "SC", SRC)


def estimates(nav):
    lst = card("Estimates", (
        '<div class="b ink" style="margin-bottom:8px">2 estimates</div>'
        '<div class="choice on"><span class="rd"></span><div style="flex:1"><b class="u">EST-2026-0012</b><small>Support at Home (SAH)<br>Home support package</small></div><div class="right">%s<div class="b mt-s">$1,842.00</div><small class="muted">23 Sep 2026</small></div>%s</div>'
        '<div class="choice mt-s"><span class="rd"></span><div style="flex:1"><b class="u">EST-2026-0018</b><small>Private<br>Additional private services</small></div><div class="right">%s<div class="b mt-s">$760.00</div><small class="muted">24 Sep 2026</small></div>%s</div>') % (
        status("Sent", ""), ic("chev-r"), status("Draft", ""), ic("chev-r")),
        icon="file-dollar", sub="Proposals and cost estimates for this enquiry.")
    summary = (
        '<div class="row">%s<div><h3 style="margin:0;font-size:20px" class="ink">EST-2026-0012 %s</h3><div class="ink">Support at Home (SAH) – Home support package</div></div><span class="sp"></span>%s%s</div>' % (
            ib("file-dollar", "", "lg"), status("Sent", ""), btn("View PDF", None, icon="file-pdf", size="sm"), btn("", None, icon="more", size="sm")))
    est_sum = card("Estimate Summary", g("1fr 1fr",
        kv([("Program", "Support at Home (SAH)"), ("Title / Purpose", "Home support package"), ("Status", "<b>Sent</b>"),
            ("Total (Ex. GST)", "<b>$1,842.00</b>"), ("Funding Portion", "<b>$1,312.00 (71.2%)</b>"), ("Client Contribution", "<b>$530.00 (28.8%)</b>")], k="120px", cls="blue"),
        kv([("Valid Until", "23 Oct 2026 (30 days)"), ("Created By", "Sarah Chen"), ("Created On", "23 Sep 2026 10:22am"),
            ("Calculator Reference", "CAL-2026-0091"), ("Source", "Calculator (Website)"),
            ("Notes", '<span class="blue small">Based on client\'s discussed needs. Includes personal care, domestic assistance and transport.</span>')], k="130px")))
    services = card("Estimated Services (4)", table(["#", "Service", "Funding Stream", "Frequency", "Qty", "Unit Price", "Total (Ex. GST)"], [
        ["1", a("Personal Care", None, "lnk u"), "SAH", "Weekly", "10", "$95.00", "$950.00"],
        ["2", a("Domestic Assistance", None, "lnk u"), "SAH", "Weekly", "6", "$85.00", "$510.00"],
        ["3", a("Transport (Zone 1)", None, "lnk u"), "SAH", "Weekly", "8", "$40.00", "$320.00"],
        ["4", a("Alternate Transport", None, "lnk u"), "SAH", "Fortnightly", "2", "$31.00", "$62.00"]], "compact") +
        '<div class="row" style="justify-content:flex-end;gap:40px;padding:10px 8px"><b class="ink">Total (Ex. GST)</b><b class="ink" style="font-size:17px">$1,842.00</b></div>',
        icon="calc", bcls="flush")
    docs = card("Estimate Documents (1)", table(["Document Name", "Type", "Date", "Uploaded By", ""], [
        ['<span class="blue">%s</span> <a class="lnk" href="#">EST-2026-0012.pdf</a>' % ic("file-pdf"), "Estimate (PDF)", "23 Sep 2026", "Sarah Chen", btn("", None, icon="more", size="xs")]]),
        icon="file", bcls="flush")
    middle = '<div class="card"><div class="card-b">%s</div></div>' % summary + est_sum + services + docs
    side = [
        card("Estimate Checklist <span class=\"pill blue round\">4/6</span>", checklist([
            ("done", "Calculation completed", "", "23 Sep 2026"), ("done", "Estimate generated", "", "23 Sep 2026"),
            ("done", "Internal review completed", "", "23 Sep 2026"), ("done", "Estimate sent to client", "", "23 Sep 2026"),
            ("empty", "Client response received", "", "Pending"), ("empty", "Outcome recorded", "", "Pending")], "plain"), icon="list-check", acts=ic("chev-u")),
        card("Client Response", '<div class="muted small">No response recorded yet.</div><div class="mt">%s</div>' % btn("Record Client Response", None, icon="pencil", size="sm", kind="block"), icon="chat"),
        card("Actions", "".join('<div class="mt-s">%s</div>' % btn(lab, tgt, icon=i, kind="block", size="sm") for i, lab, tgt in [
            ("file-pdf", "View PDF", None), ("send", "Send Again", None), ("file", "Revise Estimate", ECL + "5.html"),
            ("check-circle", "Mark as Accepted", nav.get("convert"))]), icon="bolt"),
    ]
    content = (jordan_header(nav, calc=False) + jordan_stepper(nav, 2) + jordan_tabs(nav, "Estimates", 2) +
               g("300px minmax(0,1fr) 290px", lst, '<div class="stack">%s</div>' % middle, '<div class="stack">%s</div>' % "".join(side)))
    return shell("Jordan Lee — Estimates", content, "", "enq", "SC", SRC)


def documents(nav):
    tbl = table(["Document Name", "Category", "Related To", "Date", "Uploaded By", "Status", "Actions"], [
        ['<div class="row top"><span class="red">%s</span><div><a class="lnk" href="#">EST-2026-0012.pdf</a><small>Estimate for Support at Home</small></div></div>' % ic("file-pdf"),
         "Estimate", "EST-2026-0012", "23 Sep 2026<br>10:25am", "Sarah Chen", status("Current", ""), btn("", None, icon="more", size="xs")],
        ['<div class="row top"><span class="blue">%s</span><div><a class="lnk" href="#">Jordan_Initial_Enquiry_Form.pdf</a><small>Online enquiry form</small></div></div>' % ic("file"),
         "Client Information", "Enquiry", "23 Sep 2026<br>10:15am", "System", status("Current", ""), btn("", None, icon="more", size="xs")]], check=True)
    filt = '<div class="row wrap" style="padding:10px 12px"><label class="search" style="width:230px">%s<input placeholder="Search documents..."></label>%s%s%s<span class="sp"></span><span class="small">Sort by</span>%s</div>' % (
        ic("search"), sel_("All Categories", w="130px"), sel_("All Statuses", w="125px"), sel_("All Uploads", w="125px"), sel_("Date (Newest)", w="150px"))
    main = card("Documents", filt + tbl + '<div class="pager">Showing 2 of 2 documents</div>', icon="file", sub="Manage all documents related to this enquiry.",
                acts=btn("Upload Document", None, kind="primary", icon="plus"), bcls="flush")
    cats = [("Client Information", 0), ("Assessment &amp; Care Planning", 0), ("Estimates", 1), ("Service Agreements", 0),
            ("Funding &amp; Budget", 0), ("Identification", 0), ("Correspondence", 0), ("Other", 1)]
    side = [
        card("Document Checklist <span class=\"pill blue round\">1/4</span>", checklist([
            ("done", "Enquiry form received", "", "23 Sep 2026"), ("empty", "Identification documents", "", "Pending"),
            ("empty", "Supporting documents (e.g. care plan)", "", "Pending"), ("empty", "Estimate document saved", "", "Pending")], "plain"),
            icon="list-check", acts=ic("chev-u")),
        card("Quick Actions", "".join('<div class="mt-s">%s</div>' % btn(lab, None, icon="file", kind="block", size="sm") for lab in [
            "Upload Document", "Create from Template", "Request Document from Client", "Generate Estimate PDF"]), icon="bolt"),
        card("Document Categories", "".join('<div class="row" style="padding:4px 0">%s<span class="blue small">%s</span><span class="sp"></span><span class="pill gray round">%d</span></div>' % (
            ic("folder", "blue"), c, n) for c, n in cats), icon="folder"),
    ]
    content = jordan_header(nav, calc=False) + jordan_stepper(nav, 2) + jordan_tabs(nav, "Documents", 2) + body_with_side(main, "".join(side))
    return shell("Jordan Lee — Documents", content, "", "enq", "SC", SRC)


NOTES = [
    ("SC", "Sarah Chen", "Care Manager", "23 Sep 2026 4:05pm", ("Next Steps", "yellow"), "Awaiting assessment booking",
     "Sent availability options to client via email. Waiting for confirmation."),
    ("KL", "Karen Lim", "Team Leader", "23 Sep 2026 2:15pm", ("Internal Review", "blue"), "Referral for assessment",
     "Reviewed enquiry. Suitable for SAH program. Please arrange initial assessment and prepare estimate after assessment. Check for potential AT needs (mobility)."),
    ("SC", "Sarah Chen", "Care Manager", "23 Sep 2026 11:30am", ("Client Discussion", "green"), "Initial enquiry call",
     "Spoke with Jordan regarding support at home services. Interested in personal care and domestic assistance. Prefers morning services, 2–3 times per week. Will send information pack and book assessment. Follow up next week."),
]


def notes_list():
    out = []
    for ini, name, role, when, (cat, color), title, body in NOTES:
        out.append('<div class="card"><div class="card-b g" style="--cols:200px 1fr auto">'
                   '<div class="row">%s<div><b class="ink">%s</b><div class="muted small">%s</div></div></div>'
                   '<div><div class="row" style="gap:24px"><span class="muted">%s</span>%s<span class="muted small">%s Internal only</span></div>'
                   '<div class="b blue mt-s">%s</div><div class="blue small mt-s">%s</div></div><div>%s</div></div></div>' % (
                       av(ini, "lg" if False else ""), name, role, when, pill(cat, color, cls="round"), ic("lock"), title, body,
                       btn("", None, icon="more", size="sm")))
    return '<div class="stack">%s</div>' % "".join(out)


def notes_filters():
    return '<div class="row wrap">%s%s%s%s<span class="sp"></span><span class="small">Sort by</span>%s</div>' % (
        '<label class="search" style="width:240px">%s<input placeholder="Search notes..."></label>' % ic("search"),
        sel_("All Categories", w="140px"), sel_("All Staff", w="130px"), sel_("All Dates", w="130px"), sel_("Date (Newest)", w="160px"))


def note_categories():
    cats = [("#15803d", "Client Discussion", 1), ("#2563eb", "Internal Review", 1), ("#eab308", "Next Steps", 1), ("#dc2626", "Risk / Compliance", 0),
            ("#7c3aed", "Funding", 0), ("#0891b2", "Assessment", 0), ("#64748b", "General", 0)]
    return card("Note Categories", "".join('<div class="row" style="padding:4px 0"><span class="dot" style="width:12px;height:12px;background:%s"></span><span class="blue small">%s</span><span class="sp"></span><span class="pill blue round">%d</span></div>' % c for c in cats),
                icon="file")


def add_note_form(nav, annotated=False):
    body = (fld("Note Category", sel_("Select category", ph=True), req=True) + '<div class="mt-s"></div>' +
            fld("Note", ta("", "Write an internal note..."), req=True) + '<div class="mt-s"></div>' +
            callout("", "This note is for internal use only and will not be visible to clients.", "", "lock") +
            '<div class="g tight mt" style="--cols:1fr 1fr">%s%s</div>' % (btn("Cancel", nav.get("notes"), kind="block"), btn("Save note", nav.get("notes"), kind="primary block")))
    return card("Add internal note", body, icon=None if annotated else "file", acts='<a href="%s" class="ink">%s</a>' % (L(nav.get("notes")), ic("x")),
                cls="annot" if annotated else "", hcls="plain" if annotated else "")


def notes_page(nav, mode="list"):
    head = card("Internal Notes", "", icon="file", sub="Add and manage internal notes for this enquiry. Notes are visible to internal staff only.",
                acts=btn("Add internal note", nav.get("notes_add"), kind="primary lg", icon="plus") if mode == "list" else "", bcls="flush")
    main = head + notes_filters() + notes_list() + '<div class="lnk small">Showing 3 of 3 notes</div>'
    if mode == "list":
        body = '<div class="stack">%s</div>' % main
    else:
        annotated = mode == "annot"
        add_btn = '<div class="%s" style="padding:4px">%s</div>' % ("annot" if annotated else "", btn("Add internal note", nav.get("notes_add"), kind="primary lg block", icon="plus"))
        side = add_btn + note_categories() + add_note_form(nav, annotated)
        body = body_with_side(main, side, "minmax(0,1fr) 310px")
    content = jordan_header(nav, calc=False) + jordan_stepper(nav, 2) + jordan_tabs(nav, "Internal Notes", 2) + body
    return shell("Jordan Lee — Internal Notes", content, "", "enq", "SD", SRC)


def history(nav):
    rows = [
        ("23 Sep 2026&nbsp; 4:20pm", "Song Doan", "file", "orange", ("Internal Note", "yellow"), "Follow up required", "Client interested in Support at Home services. Needs assessment booking...", "-"),
        ("23 Sep 2026&nbsp; 4:15pm", "Song Doan", "clip", "blue", ("Document", "blue"), "Uploaded document", "Client Enquiry Form.pdf", "Document"),
        ("23 Sep 2026&nbsp; 4:10pm", "Song Doan", "dollar", "purple", ("Estimate", "purple"), "Estimate created", "Support at Home - Initial Estimate (EST-2026-0078)", "EST-2026-0078"),
        ("23 Sep 2026&nbsp; 4:05pm", "Sarah Chen", "chat", "blue", ("Interaction", "blue"), "Awaiting assessment booking", "Sent availability options to client via email. Waiting for confirmation.", "Interaction #1"),
        ("23 Sep 2026&nbsp; 3:45pm", "Karen Lim", "calendar", "green", ("Appointment", "green"), "Appointment created", "Initial consultation (not yet confirmed)", "APT-2026-0156"),
        ("23 Sep 2026&nbsp; 2:15pm", "Karen Lim", "tag", "gray", ("Status Change", "gray"), "Status changed to Estimate Prepared", "From In Progress", "-"),
        ("23 Sep 2026&nbsp; 1:30pm", "Sarah Chen", "user", "teal", ("Assigned", "teal"), "Assigned to team", "Assigned to Support Team", "-"),
        ("23 Sep 2026&nbsp; 11:30am", "Sarah Chen", "chat", "blue", ("Interaction", "blue"), "Initial enquiry call", "Spoke with Jordan regarding support at home services...", "Interaction #1"),
        ("23 Sep 2026&nbsp; 11:00am", "System", "plus", "blue", ("Created", "gray"), "Enquiry created", "Enquiry submitted via website (calculator)", "-"),
    ]
    link_for = {"Document": nav.get("documents"), "EST-2026-0078": nav.get("estimates"), "Interaction #1": nav.get("interactions"),
                "APT-2026-0156": nav.get("appointments")}
    body = table(["Date &amp; Time %s" % ic("arrow-d"), "User", "Activity Type", "Details", "Related To"], [
        [d, u, '<div class="row"><span class="%s">%s</span>%s</div>' % (c, ic(i), pill(t, tc, cls="round wide")),
         '<b class="ink small">%s</b><small class="blue">%s</small>' % (h, s), a(r, link_for.get(r), "lnk") if r != "-" else "-"]
        for d, u, i, c, (t, tc), h, s, r in rows], "lined")
    filt = '<div class="row wrap" style="padding:10px 12px"><label class="search" style="width:250px">%s<input placeholder="Search history..."></label>%s%s%s<span class="sp"></span>%s</div>' % (
        ic("search"), sel_("All Activity Types", w="180px"), sel_("All Users", w="190px"), sel_("All Dates", w="190px"), btn("Clear Filters", None, size="sm", kind="gray"))
    main = card("History", filt + body + pager("Showing 9 of 9 history records", rows_per="20"), icon="history",
                sub="Complete activity history for this enquiry, including status changes, interactions, documents, appointments and notes.",
                acts=btn("Export History", None, icon="download"), bcls="flush")
    content = jordan_header(nav, calc=False) + jordan_stepper(nav, 2) + jordan_tabs(nav, "History", 2) + main
    return shell("Jordan Lee — History", content, "", "enq", "SD", SRC)


def log_interaction(nav):
    close = nav.get("interactions")
    person = '<div class="card"><div class="card-b row" style="gap:28px">%s<div><b class="ink" style="font-size:18px">Jordan Lee</b><div class="row small">ENQ-2026-0048 %s</div></div>%s</div></div>' % (
        av("JL", "lg"), pill("New Client / Services", "green", "handshake", "round"),
        "".join('<div style="border-left:1px solid var(--line);padding-left:20px"><div class="muted small">%s</div><b>%s</b></div>' % kv_ for kv_ in [
            ("Phone", "0412 345 678"), ("Email", "jordan.lee@email.com"), ("Preferred Contact", "Phone"),
            ("Preferred Time", "Weekdays, 10am – 12pm"), ("Location", "Sydney NSW")]))

    def step(n, title, body, sub=""):
        return '<section class="card"><div class="card-h"><span class="ib">%s</span><div><h3>%s %s</h3></div></div><div class="card-b">%s</div></section>' % (n, title, sub, body)

    s1 = step(1, "Interaction Details", form([
        fld("Date &amp; Time", '<div class="row">%s%s</div>' % (date("24/09/2026"), sel_("10:30 AM", w="160px")), req=True),
        fld("Interaction Type", seg(["Phone", "Email", "SMS", "Meeting", "Note"], "Phone", ["phone", "mail", "chat", "calendar", "file"]), req=True, span=2),
        fld("Direction", '<div class="row" style="height:34px;gap:20px">%s%s</div>' % (radio("Outbound (we contacted)", True, "dir"), radio("Inbound (they contacted us)", False, "dir")), req=True),
        fld("Contact Method", sel_("Mobile")),
        fld("Duration", '<div class="row">%s<span class="muted">mins</span></div>' % inp("12", w="90px")),
    ]))
    s2 = step(2, "Interaction Content", form([
        fld("Subject", sel_("Initial contact – discuss needs"), req=True, span=2), fld("Outcome", sel_("Spoke to client"), req=True),
        fld("Discussion Notes", '<div class="ta" style="padding:0"><div class="toolbar"><b>B</b><i>I</i><u>U</u>%s%s</div><div style="padding:8px 14px" class="small">Spoke with Jordan to discuss his current situation and support needs.<ul style="margin:4px 0">'
            '<li>Currently living at home, no current provider.</li><li>Interested in Support at Home services, particularly personal care and transport.</li>'
            '<li>Prefers phone contact and is available weekdays 10am – 12pm.</li><li>Requested an estimate and would like to discuss options further.</li></ul></div><span class="cnt">412/2000</span></div>' % (ic("list"), ic("link")),
            req=True, span=3)], "1fr 1fr 1fr"))
    s3 = step(3, "Key Information Discussed", '<div class="g" style="--cols:1fr 1fr">%s%s</div>' % (
        '<div class="stack" style="--x:0">%s</div>' % "".join('<div>%s</div>' % cbx(t, True) for t in [
            "Current situation discussed", "Services of interest discussed", "Funding / program discussed", "Preferred contact time confirmed"]),
        '<div class="stack">%s</div>' % "".join('<div>%s</div>' % cbx(t, c) for t, c in [
            ("Existing provider discussed", False), ("Immediate concerns identified", False), ("Appointment booked", False), ("Estimate to be prepared", True)])))
    s4 = step(4, "Next Steps", form([
        fld("Follow-up Required?", '<div class="row" style="height:34px;gap:16px">%s%s</div>' % (radio("Yes", True, "fu"), radio("No", False, "fu"))),
        fld("Follow-up Type", sel_("Phone call")), fld("Preferred Date", date("26/09/2026")), fld("Preferred Time", sel_("10:00 AM")),
        fld("Follow-up Notes", inp("Call back to discuss estimate options and answer any questions."), span=4)], "1fr 1fr 1fr 1fr"),
        '<small class="muted xs" style="font-weight:400">%s Next steps will be tracked in the enquiry status and checklist. No separate tasks are created.</small>' % ic("info"))
    progress_steps = [("New", "23 Sep", "done"), ("Assigned", "", "done"), ("Contacted", "24 Sep", "cur"), ("In Progress", "", ""),
                      ("Estimate Prepared", "", ""), ("Awaiting Response", "", ""), ("Successful", "", "")]
    def dot(state):
        if state == "done":
            return '<span class="sd done lg" style="background:var(--primary);border-color:var(--primary)">%s</span>' % ic("check")
        return '<span class="sd %s lg"></span>' % ("prog" if state == "cur" else "todo")
    prog = '<div class="eprog">%s</div>' % "".join(
        '<div class="ep"><div>%s</div><div class="%s">%s</div><div class="xs muted">%s</div></div>' % (
            dot(s_), "blue" if s_ == "cur" else "ink", t, d) for t, d, s_ in progress_steps)
    side = [
        card("Interaction Status", callout("Completed", "This interaction will update the enquiry status and checklist automatically.", "ok", "check-circle"), icon="list"),
        card("Interaction Checklist (4/6)", checklist([("done", "Log interaction"), ("done", "Select interaction type"), ("done", "Record discussion notes"),
                                                        ("done", "Set outcome"), ("empty", "Add follow-up (if required)"), ("empty", "Capture key information")], "plain"), icon="list-check"),
        card("Recent Interactions", '<ul class="tl">%s</ul>' % "".join(
            '<li>%s<div><small>%s</small><b>%s</b><small>%s</small></div><div class="right">%s<div class="who mt-s">%s</div></div></li>' % (
                ib(i, c), w, t, s, status("Completed", ""), who) for i, c, w, t, s, who in [
                ("phone", "", "24 Sep 2026, 10:30am", "Phone call – Spoke to client", "Discussed needs and services.", av("SC", "sm") + " Sarah Chen"),
                ("globe", "gray", "23 Sep 2026, 10:15am", "Website enquiry received", "Submitted via website calculator.", "System"),
                ("settings", "gray", "23 Sep 2026, 10:20am", "Added to intake queue", "Enquiry automatically added.", "System")]),
             icon="chat", acts=a("View all", nav.get("interactions"), "lnk small u")),
        card("Enquiry Progress", prog, icon="chart-box", acts=a("View Enquiry", nav.get("overview"), "lnk small u")),
    ]
    content = ('<div class="modal"><div class="modal-h">%s<div><h1>Log Interaction</h1><p>Record a call, email, SMS, meeting or note for this enquiry.</p></div><a class="x" href="%s">%s</a></div>'
               '<div class="modal-b stack">%s%s</div><div class="modal-f">%s<span class="sp"></span>%s</div></div>') % (
        ib("chat", "", "sq lg"), L(close), ic("x"), person,
        g("minmax(0,1fr) 470px", '<div class="stack">%s%s%s%s</div>' % (s1, s2, s3, s4), '<div class="stack">%s</div>' % "".join(side)),
        btn("Cancel", close, size="lg"), btn("Save Interaction", close, kind="primary", size="lg", icon_r="chev-d"))
    return modal_page("Log Interaction — Jordan Lee", content, "", full=True)
