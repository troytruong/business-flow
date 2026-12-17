"""Generate the ATS Pro Care prototype: one HTML file next to every mockup PNG in Module 1 and Module 2.

Usage:  python3 Business-flow/assets/build/build.py
Re-running overwrites the generated HTML files; it never touches the PNGs.
"""
import os
import re
import sys
from urllib.parse import unquote

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from lib import *  # noqa: E402
import pages_est as E  # noqa: E402
import pages_misc as M  # noqa: E402
import pages_client as CL  # noqa: E402
import pages_enq2 as E2  # noqa: E402
import pages_est2 as ES2  # noqa: E402
import pages_m2 as M2P  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))

# Client 11's mockup is the Jordan Lee enquiry notes screen; its tabs go to that enquiry record (ENQ-000789).
NC_NAV = {"overview": E2.EC["6"], "interactions": E2.EC["8"], "appointments": E2.EC["10"], "estimates": E2.EC["11"], "documents": E2.EC["12"],
          "notes": E2.EC["13"], "notes_add": E2.EC["13"], "notes_annot": E2.EC["13"], "history": E2.EC["14"], "assign": None, "log": E2.EC["8.1"],
          "convert": None}

G_LE, G_EST, G_M2 = "Enquiries", "Estimates &amp; Proposals", "Module 2 — Relationships &amp; Agreements"
G_CB = "Client &amp; Identity Backbone — Mary Smith (CL-000123)"
G_EC = "Existing client enquiry — Jordan Lee (ENQ-000789)"
G_ES = "Existing supplier enquiry — ABC Care Services (ENQ-000478)"
G_NCL = "New client enquiry — Emily Wilson (ENQ-001246)"
G_NS = "New supplier enquiry — Sunrise Community Care (ENQ-001358)"
G_EN = "New estimate — new client"
G_EX = "New estimate — existing client (Grace Nguyen)"
G_ECN = "New commercial estimate — new supplier"
G_ECE = "New commercial estimate — existing supplier (Liam Carter)"

PAGES = [
    (HOME, "Enquiries (home)", G_LE, M.enquiries_home),



    (E2.EC["1"], "1 Search (Universal)", G_EC, E2.ec_search),
    (E2.EC["2"], "2 Verify Contact / Authority", G_EC, E2.ec_verify),
    (E2.EC["3"], "3 Enquiry Reason", G_EC, E2.ec_reason),
    (E2.EC["4"], "4 Enquiry Details", G_EC, E2.ec_details),
    (E2.EC["5"], "5 Review & Create — ENQ-000789 created", G_EC, E2.ec_review),
    (E2.EC["6"], "Enquiry Record — Overview", G_EC, E2.ec_overview),
    (E2.EC["7"], "Enquiry Record — Linked Clients", G_EC, E2.ec_linked_clients),
    (E2.EC["8"], "Enquiry Record — Interactions", G_EC, E2.ec_interactions),
    (E2.EC["8.1"], "Add Interaction (drawer)", G_EC, E2.ec_add_interaction),
    (E2.EC["9"], "Enquiry Record — Linked Enquiries", G_EC, E2.ec_linked_enquiries),
    (E2.EC["10"], "Enquiry Record — Appointments", G_EC, E2.ec_appointments),
    (E2.EC["11"], "Enquiry Record — Estimates", G_EC, E2.ec_estimates),
    (E2.EC["12"], "Enquiry Record — Documents", G_EC, E2.ec_documents),
    (E2.EC["13"], "Enquiry Record — Internal Notes", G_EC, E2.ec_notes),
    (E2.EC["14"], "Enquiry Record — History (Audit Log)", G_EC, E2.ec_history),

    (E2.ES["1"], "1 Search (Universal)", G_ES, E2.es_search),
    (E2.ES["2"], "2 Verify Contact / Authority", G_ES, E2.es_verify),
    (E2.ES["3"], "3 Enquiry Reason", G_ES, E2.es_reason),
    (E2.ES["4"], "4 Enquiry Details", G_ES, E2.es_details),
    (E2.ES["5"], "5 Review & Create", G_ES, E2.es_review),
    (E2.ES["6"], "Create Enquiry — ENQ-000478 created", G_ES, E2.es_created),
    (E2.ES["7"], "Enquiry Record — Overview", G_ES, E2.es_overview),
    (E2.ES["8"], "Enquiry Record — Linked Clients", G_ES, E2.es_linked_clients),
    (E2.ES["9"], "Enquiry Record — Interactions", G_ES, E2.es_interactions),
    (E2.ES["10"], "Enquiry Record — Linked Enquiries", G_ES, E2.es_linked_enquiries),
    (E2.ES["11"], "Enquiry Record — Commercial Agreement", G_ES, E2.es_agreement),
    (E2.ES["12"], "Enquiry Record — Fees & Invoices", G_ES, E2.es_fees),
    (E2.ES["13"], "Enquiry Record — Documents", G_ES, E2.es_documents),
    (E2.ES["14"], "Enquiry Record — Internal Notes", G_ES, E2.es_notes),
    (E2.ES["15"], "Enquiry Record — History", G_ES, E2.es_history),

    (E2.NCL["1"], "New Client — Client Search (no match)", G_NCL, E2.ncl_search),
    (E2.NCL["2"], "2 Verify Contact / Authority", G_NCL, E2.ncl_verify),
    (E2.NCL["3"], "3 Enquiry Reason", G_NCL, E2.ncl_reason),
    (E2.NCL["4"], "4 Enquiry Details", G_NCL, E2.ncl_details),
    (E2.NCL["5"], "5 Review & Create", G_NCL, E2.ncl_review),
    (E2.NCL["7"], "Enquiry Record — Overview (Qualified)", G_NCL, E2.ncl_overview),
    (E2.NCL["7.1"], "Convert to Client — step 1 of 4", G_NCL, lambda: E2.ncl_convert(1)),
    (E2.NCL["7.2"], "Convert to Client — step 2 of 4", G_NCL, lambda: E2.ncl_convert(2)),
    (E2.NCL["7.3"], "Convert to Client — step 3 of 4", G_NCL, lambda: E2.ncl_convert(3)),
    (E2.NCL["7.4"], "Convert to Client — step 4 of 4", G_NCL, lambda: E2.ncl_convert(4)),
    (E2.NCL["8"], "Enquiry Record — Linked Clients", G_NCL, E2.ncl_linked_clients),
    (E2.NCL["8.1"], "Create Related Record (modal)", G_NCL, E2.ncl_related_record),
    (E2.NCL["9"], "Enquiry Record — Interactions", G_NCL, E2.ncl_interactions),
    (E2.NCL["10"], "Enquiry Record — Linked Enquiries", G_NCL, E2.ncl_linked_enquiries),
    (E2.NCL["11"], "Enquiry Record — Appointments", G_NCL, E2.ncl_appointments),
    (E2.NCL["12"], "Enquiry Record — Estimates", G_NCL, E2.ncl_estimates),
    (E2.NCL["13"], "Enquiry Record — Documents", G_NCL, E2.ncl_documents),
    (E2.NCL["14"], "Enquiry Record — Internal Notes", G_NCL, E2.ncl_notes),
    (E2.NCL["15"], "Enquiry Record — History & Audit", G_NCL, E2.ncl_history),
    (E2.NCL["edit"], "Edit New Client Details (modal)", G_NCL, E2.ncl_edit_modal),

    (E2.NS["1"], "New Supplier — Supplier Search (no match)", G_NS, E2.ns_search),
    (E2.NS["2"], "2 Verify Contact / Authority", G_NS, E2.ns_verify),
    (E2.NS["3"], "3 Enquiry Reason", G_NS, E2.ns_reason),
    (E2.NS["4"], "4 Enquiry Details", G_NS, E2.ns_details),
    (E2.NS["5"], "5 Review & Create", G_NS, E2.ns_review),
    (E2.NS["6"], "Create Enquiry — ENQ-001358 created", G_NS, E2.ns_created),
    (E2.NS["7"], "Enquiry Record — Overview", G_NS, E2.ns_overview),
    (E2.NS["7.1"], "Convert to Supplier — step 1 of 4", G_NS, lambda: E2.ns_convert(1)),
    (E2.NS["7.2"], "Convert to Supplier — step 2 of 4", G_NS, lambda: E2.ns_convert(2)),
    (E2.NS["7.3"], "Convert to Supplier — step 3 of 4", G_NS, lambda: E2.ns_convert(3)),
    (E2.NS["7.4"], "Convert to Supplier — step 4 of 4", G_NS, lambda: E2.ns_convert(4)),
    (E2.NS["8"], "Enquiry Record — Linked Clients & Contacts", G_NS, E2.ns_linked_clients),
    (E2.NS["8.1"], "Create Related Record — Contact Person (modal)", G_NS, E2.ns_rel_contact),
    (E2.NS["8.2"], "Create Related Record — Worker (modal)", G_NS, E2.ns_rel_worker),
    (E2.NS["8.3"], "Create Related Record — Linked Client (modal)", G_NS, E2.ns_rel_client),
    (E2.NS["8.4"], "Worker Record Created Successfully (modal)", G_NS, E2.ns_rel_done),
    (E2.NS["8.5"], "Enquiry Record — Linked People", G_NS, E2.ns_linked_people),
    (E2.NS["9"], "Enquiry Record — Interactions", G_NS, E2.ns_interactions),
    (E2.NS["10"], "Enquiry Record — Linked Enquiries", G_NS, E2.ns_linked_enquiries),
    (E2.NS["11"], "Enquiry Record — Appointments", G_NS, E2.ns_appointments),
    (E2.NS["12"], "Enquiry Record — Commercial Agreements", G_NS, E2.ns_agreements),
    (E2.NS["13"], "Enquiry Record — Fees & Invoices", G_NS, E2.ns_fees),
    (E2.NS["14"], "Enquiry Record — Documents", G_NS, E2.ns_documents),
    (E2.NS["15"], "Enquiry Record — Internal Notes", G_NS, E2.ns_notes),
    (E2.NS["16"], "Enquiry Record — History & Audit", G_NS, E2.ns_history),

    (CB_HOME, "Clients (list)", G_CB, CL.clients_list),
    (CL.P["1"], "Overview", G_CB, CL.overview),
    (CL.P["2"], "Identity", G_CB, CL.identity),
    (CL.P["3"], "Programs", G_CB, CL.programs),
    (CL.P["4"], "Care Plan", G_CB, CL.care_plan),
    (CL.P["5"], "Services", G_CB, CL.services),
    (CL.P["6.1"], "Funding & Budgets — Funding Overview", G_CB, CL.funding_overview),
    (CL.P["6.2"], "Funding & Budgets — Budget Plan", G_CB, CL.budget_plan),
    (CL.P["6.2.1"], "Funding & Budgets — Budget Plan (fund reservations)", G_CB, CL.fund_reservations),
    (CL.P["6.3"], "Funding & Budgets — Estimates and relationships", G_CB, CL.estimates),
    (CL.P["6.4"], "Funding & Budgets — Funding Plans", G_CB, CL.funding_plans),
    (CL.P["6.5"], "Funding & Budgets — Actual vs Plan", G_CB, CL.actual_vs_plan),
    (CL.P["7"], "Billing — Invoices", G_CB, CL.billing),
    (CL.P["7.1"], "Billing — Transaction Details", G_CB, CL.transactions),
    (CL.P["7.2"], "Billing — Adjustments", G_CB, CL.adjustments),
    (CL.P["7.3"], "Billing — Amendments", G_CB, CL.amendments),
    (CL.P["8"], "Purchase Orders", G_CB, CL.purchase_orders),
    (CL.P["9.1"], "Client Contribution — All Lines", G_CB, CL.cc_all),
    (CL.P["9.2"], "Client Contribution — Ready to Invoice", G_CB, CL.cc_ready),
    (CL.P["9.3"], "Client Contribution — Invoiced", G_CB, CL.cc_invoiced),
    (CL.P["9.4"], "Client Contribution — Adjustments", G_CB, CL.cc_adjustments),
    (CL.P["9.5"], "Client Contribution — Amendments", G_CB, CL.cc_amendments),
    (CL.P["9.6"], "Client Contribution — Gap / Review", G_CB, CL.cc_gap),
    (CL.P["10"], "Representatives & Consent", G_CB, CL.representatives),
    (CL.P["11"], "Internal Notes (the image is the Jordan Lee enquiry notes screen)", G_CB, lambda: CL.internal_notes_copy(NC_NAV)),
    (CL.P["12"], "Documents", G_CB, CL.documents),
    (CL.P["13"], "Care Team", G_CB, CL.care_team),
    (CL.P["14"], "Statements", G_CB, CL.statements),
    (CL.QI1, "Quick Interaction (drawer)", G_CB, CL.quick_interaction),
    (CL.QI2, "Billable Service Details (drawer)", G_CB, CL.billable_service),



    (EST_DASH, "Estimates Dashboard", G_EST, ES2.estimates_dashboard),

    (ES2.N["W"], "1 Start Details", G_EN, ES2.n_start),
    (ES2.N["S"], "2 Services & Pricing", G_EN, ES2.n_services),
    (ES2.N["M"], "2 Add Services (modal)", G_EN, lambda: ES2.add_services(ES2.N, ES2.n_services())),
    (ES2.N["R"], "3 Review & Price", G_EN, ES2.n_review),
    (ES2.N["F"], "4 Finalise", G_EN, ES2.n_final),
    (ES2.N["D"], "Estimate Finalised Successfully (modal)", G_EN, ES2.n_done),

    (ES2.X["W"], "1 Start Details — client + enquiry found", G_EX, ES2.x_start),
    (ES2.X["S"], "2 Services & Pricing — personal circumstances", G_EX, ES2.x_services),
    (ES2.X["M"], "2 Add Services (modal)", G_EX, lambda: ES2.add_services(ES2.X, ES2.x_services())),
    (ES2.X["R"], "3 Review & Price", G_EX, ES2.x_review),
    (ES2.X["F"], "4 Finalise", G_EX, ES2.x_final),
    (ES2.X["D"], "Estimate Finalised Successfully (modal)", G_EX, ES2.x_done),

    (ES2.CN["W"], "1 Start Details — new supplier", G_ECN, ES2.c_start_new),
    (ES2.CN["S"], "2 Services & Pricing", G_ECN, lambda: ES2.c_services(ES2.CN, "Jordan Lee", "CL-00458")),
    (ES2.CN["M"], "2 Add Services (modal)", G_ECN, lambda: ES2.add_services(ES2.CN, ES2.c_services(ES2.CN, "Jordan Lee", "CL-00458"))),
    (ES2.CN["R"], "3 Review & Price", G_ECN, lambda: ES2.c_review(ES2.CN, "Jordan Lee", "CL-00458", "HealthEquip Pty Ltd")),
    (ES2.CN["F"], "4 Finalise", G_ECN, ES2.cn_final),
    (ES2.CN["D"], "Estimate Finalised Successfully (modal)", G_ECN, ES2.cn_done),

    (ES2.CE["W"], "1 Start Details — supplier + enquiry found", G_ECE, ES2.c_start_existing),
    (ES2.CE["S"], "2 Services & Pricing", G_ECE, lambda: ES2.c_services(ES2.CE, "Liam Carter", "CL-00731")),
    (ES2.CE["M"], "2 Add Services (modal)", G_ECE, lambda: ES2.add_services(ES2.CE, ES2.c_services(ES2.CE, "Liam Carter", "CL-00731"))),
    (ES2.CE["R"], "3 Review & Price", G_ECE, lambda: ES2.c_review(ES2.CE, "Liam Carter", "CL-00731", "MedEquip Solutions Pty Ltd (SUP-004372)", True)),
    (ES2.CE["F"], "4 Finalise", G_ECE, ES2.ce_final),
    (ES2.CE["D"], "Estimate Finalised Successfully (modal)", G_ECE, ES2.ce_done),

    (EST_HOME, "Estimates & Proposals (front page)", G_EST, E.estimates_home),
    (EST_LIST, "Estimates list", G_EST, E.estimates_list),

    (M2_DASH, "Relationships & Agreements dashboard", G_M2, M.m2_dash),
    (M2_CA, "Commercial Agreements register", G_M2, M.m2_commercial),
    (M2_PS, "ABC Brokerage Agreement — pricing schedule", G_M2, M.m2_pricing),
    (AG_LINK, "ABC Brokerage Agreement — Linked Clients", G_M2, M2P.linked_clients),
    (AG_OVR, "ABC Brokerage Agreement — Client Overrides", G_M2, M2P.client_overrides),
    (AG_COMP, "ABC Brokerage Agreement — Compliance & Documents", G_M2, M2P.compliance),
    (AG_REN, "ABC Brokerage Agreement — Renewals & Versions", G_M2, M2P.renewals),
    (AG_ACT, "ABC Brokerage Agreement — Activity History", G_M2, M2P.activity),
    (CSA, "Client Service Agreements register", G_M2, M2P.csa_register),
    (CSA_M, "Client Service Agreement (modal over Mary Smith's Client Contribution)", G_M2, M2P.csa_modal),
]


def write(path, html_text):
    full = os.path.join(ROOT, path)
    with open(full, "w", encoding="utf-8") as f:
        f.write(html_text)


def main():
    pngs = set()
    for mod in ("Module 1", "Module 2"):
        for d, _, files in os.walk(os.path.join(ROOT, mod)):
            for fn in files:
                if fn.lower().endswith(".png"):
                    pngs.add(os.path.relpath(os.path.join(d, fn), ROOT))
    covered = {p[:-5] + ".png" for p, _, _, _ in PAGES}
    missing = sorted(pngs - covered)
    extra = sorted(covered - pngs)
    if missing or extra:
        sys.exit("PNG/page mismatch.\n missing pages: %s\n pages without png: %s" % (missing, extra))

    for path, title, group, builder in PAGES:
        set_current(path, path[:-5] + ".png")
        write(path, builder())
    set_current(INDEX)
    write(INDEX, M.prototype_map([(p, esc(t).replace("&amp;amp;", "&amp;"), g_) for p, t, g_, _ in PAGES]))

    # Every relative link must point at a real file.
    broken = []
    for path in [p for p, _, _, _ in PAGES] + [INDEX]:
        with open(os.path.join(ROOT, path), encoding="utf-8") as f:
            text = f.read()
        here = os.path.dirname(os.path.join(ROOT, path))
        for href in re.findall(r'(?:href|src|data-href)="([^"#][^"]*)"', text):
            if href.startswith(("http", "mailto:")) or "'" in href:  # skip JS-built hrefs
                continue
            if not os.path.exists(os.path.normpath(os.path.join(here, unquote(href)))):
                broken.append((path, href))
        # rows passed to the enquiries script as JSON
        for href in re.findall(r'"((?:\.\./|[A-Za-z0-9%])[^"]*\.html)"', text):
            if not os.path.exists(os.path.normpath(os.path.join(here, unquote(href)))):
                broken.append((path, href))
    if broken:
        sys.exit("Broken links:\n" + "\n".join("  %s -> %s" % b for b in sorted(set(broken))))
    print("Wrote %d pages + index.html; all links resolve." % len(PAGES))


if __name__ == "__main__":
    main()
