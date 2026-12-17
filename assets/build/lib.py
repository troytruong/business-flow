"""Shared building blocks for the ATS Pro Care prototype generator.

Every page is rendered to a static HTML file next to the PNG it recreates. Paths are written
relative to the Business-flow folder and turned into URL-encoded relative links per page.
"""
import html
import os
from urllib.parse import quote

# ---------------------------------------------------------------------------
# Paths (relative to Business-flow/)
# ---------------------------------------------------------------------------
INDEX = "index.html"
CSS = "assets/proto.css"
JS = "assets/proto.js"

LE = "Module 1/Enquiries/"
HOME = LE + "Home page.html"
NEWENQ = LE + "New enquiry/Existing client/1.html"  # New Enquiry opens on step 1 with Client Enquiry selected
DET = LE + "New enquiry/Details/"
NC = DET + "New Client/"
NB = DET + "New Broker/"
ORG = DET + "Organisation/"
NORG = DET + "New Organisation/"
EB = DET + "Existing broker/"
CV = NC + "Convert Enquiry to Client/"
# Mary Smith's enquiry: the one her client profile links to the Convert flow. A person is an Enquiry
# until converted; the wording here takes precedence over the mockup PNGs.
MARY_ENQ = "ENQ-2026-0051"
# The four New Enquiry flows (2026-12 mockups): Emily Wilson, Jordan Lee, Sunrise Community Care, ABC Care Services.
NE = LE + "New enquiry/"
ENC = NE + "New client/"
EEC = NE + "Existing client/"
ENS = NE + "New Supplier/"
EES = NE + "Existing Supplier/"
EST = "Module 1/Estimates/"
EST_HOME = EST + "Estimate 2.html"
EST_LIST = EST + "Estimate 1.html"
ECL = EST + "New client/"
ECM = EST + "Commercial Estimate/"
# The four estimate flows (2026-12 mockups).
EST_DASH = EST + "Modern Estimates Dashboard Interface.html"
ENN = EST + "New Estimate New client/"
ENE = EST + "New Estimate Existing client/"
ECN = EST + "New Commercial Estimate New Supplier/"
ECE = EST + "New Commercial Estimate Existing Supplier/"
M2 = "Module 2/Relationship & Agreements/"
M2_CSA = M2 + "Client Service Agreement/"
M2_DASH = M2 + "ATS Pro Care Agreements Dashboard.html"
M2_CA = M2 + "Commercial Agreements/ATS Pro Care Commercial Agreements Dashboard.html"
M2_PS = M2 + "Commercial Agreements/ATS Pro Care Pricing Schedules Dashboard.html"
AG = M2 + "Commercial Agreements/"
AG_COMP = AG + "file_000000002dbc81f8a8f3ab73d8e0e0ac.html"   # ABC Brokerage — Compliance & Documents
AG_REN = AG + "file_0000000031c082118bc27fae45d41c09.html"    # Renewals & Versions
AG_ACT = AG + "file_000000004be88230a7e7052a2f2e03c5.html"    # Activity History
AG_LINK = AG + "file_000000005da0820ba86cbc3b10e1d6ba.html"   # Linked Clients
AG_OVR = AG + "file_00000000c8788211923762175711e40f.html"    # Client Overrides
CSA = M2 + "Client Service Agreement/file_000000003dd4820bab596eee44357710.html"    # Client Service Agreements register
CSA_M = M2 + "Client Service Agreement/file_00000000bc48820ba5e7a7aa1e1a46a2.html"  # Client Service Agreement modal (Mary Smith)
CALC = ENN + "2.html"
CB = "Module 1/Clients & Identity backbone/"
CB_HOME = CB + "Client & Identity Backbone 1.html"
CBC = CB + "Client/"
CB_OVERVIEW = CBC + "Client 1.html"
CQI = CBC + "Quick interaction/"

_current = {"path": "", "png": ""}


def set_current(path, png=""):
    _current["path"] = path
    _current["png"] = png


def L(target):
    """Relative, URL-encoded href from the page being rendered to `target` (or '#')."""
    if not target:
        return "#"
    if target.startswith(("#", "http")):
        return target
    here = os.path.dirname(_current["path"]) or "."
    return quote(os.path.relpath(target, here))


def esc(s):
    return html.escape(str(s), quote=True)


# ---------------------------------------------------------------------------
# Icons
# ---------------------------------------------------------------------------
ICONS = {
    "search": '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>',
    "chev-d": '<path d="m6 9 6 6 6-6"/>',
    "chev-u": '<path d="m6 15 6-6 6 6"/>',
    "chev-l": '<path d="m15 6-6 6 6 6"/>',
    "chev-r": '<path d="m9 6 6 6-6 6"/>',
    "arrow-r": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "arrow-l": '<path d="M19 12H5M11 6l-6 6 6 6"/>',
    "arrow-d": '<path d="M12 5v14M6 13l6 6 6-6"/>',
    "bell": '<path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.9 1.9 0 0 0 3.4 0"/>',
    "home": '<path d="m3 10 9-7 9 7v10a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z"/>',
    "users": '<circle cx="9" cy="8" r="4"/><path d="M2 21v-1a6 6 0 0 1 6-6h2a6 6 0 0 1 6 6v1"/><path d="M16 4a4 4 0 0 1 0 8"/><path d="M22 21v-1a6 6 0 0 0-4-5.6"/>',
    "user": '<circle cx="12" cy="8" r="4"/><path d="M4 21v-1a7 7 0 0 1 7-7h2a7 7 0 0 1 7 7v1"/>',
    "user-solid": '<circle cx="12" cy="7.5" r="4.5" fill="currentColor" stroke="none"/><path d="M3 22v-1.5A7.5 7.5 0 0 1 10.5 13h3a7.5 7.5 0 0 1 7.5 7.5V22z" fill="currentColor" stroke="none"/>',
    "users-solid": '<circle cx="9" cy="8" r="4" fill="currentColor" stroke="none"/><path d="M1.5 21v-1A6.5 6.5 0 0 1 8 13.5h2A6.5 6.5 0 0 1 16.5 20v1z" fill="currentColor" stroke="none"/><circle cx="17" cy="8" r="3" fill="currentColor" stroke="none" opacity=".55"/><path d="M18 21v-1a8 8 0 0 0-2-5.3h1A5.5 5.5 0 0 1 22.5 20v1z" fill="currentColor" stroke="none" opacity=".55"/>',
    "user-plus": '<circle cx="9" cy="8" r="4"/><path d="M2 21v-1a7 7 0 0 1 11-5.7M19 14v6M16 17h6"/>',
    "handshake": '<path d="m11 17 2 2a1 1 0 1 0 3-3"/><path d="m14 14 2.5 2.5a1 1 0 1 0 3-3l-3.9-3.9a3 3 0 0 0-4.2 0l-.9.9a1 1 0 1 1-3-3l2.8-2.8a5.8 5.8 0 0 1 7.1-.9l.5.3a4 4 0 0 0 2.6.6H21"/><path d="m21 3 1 11h-2"/><path d="M3 3 2 14l6.5 6.5a1 1 0 1 0 3-3"/><path d="M3 4h8"/>',
    "worker": '<circle cx="12" cy="9" r="4"/><path d="M8 6h8"/><path d="M5 21v-1a7 7 0 0 1 14 0v1"/>',
    "calc": '<rect x="4" y="2" width="16" height="20" rx="2"/><path d="M8 6h8M8 11h.01M12 11h.01M16 11h.01M8 15h.01M12 15h.01M16 15h.01M8 19h.01M12 19h.01M16 19h.01"/>',
    "chart-box": '<rect x="3" y="3" width="18" height="18" rx="2"/><path d="m7 15 3-3 3 2 4-5"/>',
    "file-dollar": '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/><path d="M14 11.5h-2.5a1.5 1.5 0 0 0 0 3h1a1.5 1.5 0 0 1 0 3H10M12 10v1.5M12 17.5V19"/>',
    "file": '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6M8 13h8M8 17h5"/>',
    "file-pdf": '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/><path d="M7.5 17v-4h1.3a1.2 1.2 0 0 1 0 2.4H7.5M11.5 17v-4h1a2 2 0 0 1 0 4zM16.5 13h-1.5v4M15 15h1.3"/>',
    "list": '<rect x="3" y="3" width="18" height="18" rx="2"/><path d="M7 8h10M7 12h10M7 16h10"/>',
    "list-check": '<path d="M11 6h10M11 12h10M11 18h10M3 6l1.5 1.5L7 5M3 12l1.5 1.5L7 11M3 18l1.5 1.5L7 17"/>',
    "clipboard": '<rect x="5" y="4" width="14" height="17" rx="2"/><path d="M9 4V3h6v1M9 10h6M9 14h6M9 18h3"/>',
    "heart-pulse": '<path d="M19 14c1.5-1.5 3-3.2 3-5.5A5.5 5.5 0 0 0 12 5a5.5 5.5 0 0 0-10 3.5c0 2.3 1.5 4 3 5.5l7 7z"/><path d="M3.2 12H9l.5-1 2 4.5 2-7 1.5 3.5h5.3"/>',
    "heart": '<path d="M12 20s-8-5-8-11a4.5 4.5 0 0 1 8-2.8A4.5 4.5 0 0 1 20 9c0 6-8 11-8 11z"/>',
    "ticket": '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M8 3v4M16 3v4M3 11h18M8 15h3"/>',
    "calendar": '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M8 3v4M16 3v4M3 10h18M8 14h2M12 14h2M8 17h2M12 17h2"/>',
    "receipt": '<rect x="3" y="3" width="18" height="18" rx="2"/><path d="M14.5 8H11a2 2 0 0 0 0 4h2a2 2 0 0 1 0 4H9M12 6v2M12 16v2"/>',
    "coins": '<circle cx="8" cy="8" r="6"/><path d="M18.1 10.4A6 6 0 1 1 10.3 18"/><path d="M7 6h1v4M16.7 13.9l.7.7-2.8 2.8"/>',
    "report": '<rect x="3" y="3" width="14" height="18" rx="2"/><path d="M7 8h6M7 12h4"/><circle cx="17" cy="16" r="4"/><path d="m20 19 2 2"/>',
    "settings": '<path d="M12.2 2h-.4a2 2 0 0 0-2 2v.2a2 2 0 0 1-1 1.7l-.4.3a2 2 0 0 1-2 0l-.2-.1a2 2 0 0 0-2.7.7l-.2.4a2 2 0 0 0 .7 2.7l.2.1a2 2 0 0 1 1 1.7v.5a2 2 0 0 1-1 1.8l-.2.1a2 2 0 0 0-.7 2.7l.2.4a2 2 0 0 0 2.7.7l.2-.1a2 2 0 0 1 2 0l.4.3a2 2 0 0 1 1 1.7v.2a2 2 0 0 0 2 2h.4a2 2 0 0 0 2-2v-.2a2 2 0 0 1 1-1.7l.4-.3a2 2 0 0 1 2 0l.2.1a2 2 0 0 0 2.7-.7l.2-.4a2 2 0 0 0-.7-2.7l-.2-.1a2 2 0 0 1-1-1.8v-.5a2 2 0 0 1 1-1.7l.2-.1a2 2 0 0 0 .7-2.7l-.2-.4a2 2 0 0 0-2.7-.7l-.2.1a2 2 0 0 1-2 0l-.4-.3a2 2 0 0 1-1-1.7V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/>',
    "headset": '<path d="M3 14h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a9 9 0 0 1 18 0v7a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3"/>',
    "upload": '<path d="M12 16V4M7 9l5-5 5 5"/><path d="M4 16v3a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-3"/>',
    "download": '<path d="M12 4v12M7 11l5 5 5-5"/><path d="M4 16v3a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-3"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "plus-circle": '<circle cx="12" cy="12" r="9"/><path d="M12 8v8M8 12h8"/>',
    "phone": '<path d="M22 16.9v3a2 2 0 0 1-2.2 2 19.8 19.8 0 0 1-8.6-3.1 19.5 19.5 0 0 1-6-6A19.8 19.8 0 0 1 2.1 4.2 2 2 0 0 1 4.1 2h3a2 2 0 0 1 2 1.7c.1 1 .4 1.9.7 2.8a2 2 0 0 1-.5 2.1L8 9.9a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.4c.9.3 1.8.6 2.8.7a2 2 0 0 1 1.7 2z"/>',
    "mail": '<rect x="2" y="4" width="20" height="16" rx="2"/><path d="m22 7-10 6L2 7"/>',
    "pin": '<path d="M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0z"/><circle cx="12" cy="10" r="3"/>',
    "x": '<path d="M18 6 6 18M6 6l12 12"/>',
    "star": '<path d="m12 2 3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z"/>',
    "star-solid": '<path d="m12 2 3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z" fill="currentColor"/>',
    "filter": '<path d="M22 3H2l8 9.5V19l4 2v-8.5z"/>',
    "more": '<circle cx="5" cy="12" r="1.3" fill="currentColor"/><circle cx="12" cy="12" r="1.3" fill="currentColor"/><circle cx="19" cy="12" r="1.3" fill="currentColor"/>',
    "more-v": '<circle cx="12" cy="5" r="1.3" fill="currentColor"/><circle cx="12" cy="12" r="1.3" fill="currentColor"/><circle cx="12" cy="19" r="1.3" fill="currentColor"/>',
    "check": '<path d="M20 6 9 17l-5-5"/>',
    "check-circle": '<circle cx="12" cy="12" r="9"/><path d="m8 12 3 3 5-6"/>',
    "x-circle": '<circle cx="12" cy="12" r="9"/><path d="m9 9 6 6M15 9l-6 6"/>',
    "minus": '<path d="M6 12h12"/>',
    "circle": '<circle cx="12" cy="12" r="8"/>',
    "chat": '<path d="M21 11.5a8.4 8.4 0 0 1-9 8.4 8.6 8.6 0 0 1-3.8-.9L3 21l1.9-5.7A8.4 8.4 0 0 1 12.5 3h.5a8.5 8.5 0 0 1 8 8z"/>',
    "edit": '<path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/><path d="M18.5 2.5a2.1 2.1 0 0 1 3 3L12 15l-4 1 1-4z"/>',
    "pencil": '<path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L8 18l-4 1 1-4z"/>',
    "broker": '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/><circle cx="12" cy="13" r="2"/><path d="M8.5 19a3.5 3.5 0 0 1 7 0"/>',
    "logo": '<path d="M4 7l5 10 3-6 3 6 5-10" stroke-width="2.4"/><path d="M12 4c1.5-1.5 4-1.5 5 .5" stroke-width="2"/>',
    "enquiry": '<rect x="4" y="3" width="13" height="17" rx="2"/><path d="M8 3v2h5V3"/><circle cx="15.5" cy="15.5" r="3.5"/><path d="m18 18 2.5 2.5"/>',
    "building": '<rect x="4" y="3" width="16" height="18" rx="1"/><path d="M9 7h1M14 7h1M9 11h1M14 11h1M9 15h1M14 15h1M10 21v-3h4v3"/>',
    "trophy": '<path d="M8 21h8M12 17v4M7 4h10v5a5 5 0 0 1-10 0z"/><path d="M17 5h3v2a3 3 0 0 1-3 3M7 5H4v2a3 3 0 0 0 3 3"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "flag": '<path d="M5 21V4M5 4h11l-2 4 2 4H5"/>',
    "link": '<path d="M10 14a5 5 0 0 0 7 0l3-3a5 5 0 0 0-7-7l-1 1"/><path d="M14 10a5 5 0 0 0-7 0l-3 3a5 5 0 0 0 7 7l1-1"/>',
    "clip": '<path d="m21 11-9 9a5 5 0 0 1-7-7l9-9a3.5 3.5 0 0 1 5 5l-9 9a2 2 0 0 1-3-3l8-8"/>',
    "dollar": '<circle cx="12" cy="12" r="9"/><path d="M15 9.5a2.5 2.5 0 0 0-2.5-1.5h-1a2 2 0 0 0 0 4h1a2 2 0 0 1 0 4h-1A2.5 2.5 0 0 1 9 14.5M12 6.5V8M12 16v1.5"/>',
    "tag": '<path d="M3 12V4a1 1 0 0 1 1-1h8l9 9-9 9z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "eye": '<path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "eye-off": '<path d="M3 3l18 18M10.6 5.1A10.4 10.4 0 0 1 12 5c6.5 0 10 7 10 7a17 17 0 0 1-3 3.8M6.6 6.6A17 17 0 0 0 2 12s3.5 7 10 7a9.7 9.7 0 0 0 5.4-1.6"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/>',
    "trash": '<path d="M3 6h18M8 6V4h8v2M6 6l1 15h10l1-15M10 11v6M14 11v6"/>',
    "shield": '<path d="M12 3 4 6v6c0 5 3.5 8 8 9 4.5-1 8-4 8-9V6z"/><path d="m9 12 2 2 4-4"/>',
    "hourglass": '<path d="M6 3h12M6 21h12M7 3c0 5 5 6 5 9s-5 4-5 9M17 3c0 5-5 6-5 9s5 4 5 9"/>',
    "refresh": '<path d="M20 12a8 8 0 1 1-2.3-5.7L20 8"/><path d="M20 3v5h-5"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
    "card": '<rect x="2" y="5" width="20" height="14" rx="2"/><path d="M2 10h20M6 15h4"/>',
    "bank": '<path d="M3 10h18L12 4zM5 10v8M9 10v8M15 10v8M19 10v8M3 21h18"/>',
    "stetho": '<path d="M5 3v6a5 5 0 0 0 10 0V3"/><path d="M10 14v2a5 5 0 0 0 10 0v-3"/><circle cx="20" cy="11" r="2"/>',
    "utensils": '<path d="M6 3v8M4 3v5a2 2 0 0 0 4 0V3M6 11v10M17 3c-2 0-3 3-3 7h3v11"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "alert": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "alert-solid": '<circle cx="12" cy="12" r="11" fill="currentColor" stroke="none"/><path d="M12 6.5v7M12 17v.5" stroke="#fff" stroke-width="2.8"/>',
    "warn": '<path d="M12 3 2 21h20z"/><path d="M12 10v5M12 18v.5"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-3.5 10.9c.6.5 1 1.3 1 2.1h5c0-.8.4-1.6 1-2.1A6 6 0 0 0 12 3z"/>',
    "bolt": '<path d="M13 2 4 14h7l-1 8 9-12h-7z"/>',
    "folder": '<path d="M3 6a1 1 0 0 1 1-1h5l2 2h9a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z"/>',
    "history": '<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5M12 7v5l3 2"/>',
    "bars": '<path d="M5 20V11M10 20V5M15 20v-7M20 20V9"/>',
    "pie": '<path d="M12 3v9h9a9 9 0 1 1-9-9z"/><path d="M15 3.5A9 9 0 0 1 20.5 9H15z"/>',
    "video": '<rect x="2" y="6" width="14" height="12" rx="2"/><path d="m16 10 6-3v10l-6-3"/>',
    "send": '<path d="M22 2 11 13M22 2l-7 20-4-9-9-4z"/>',
    "columns": '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M9 4v16M15 4v16"/>',
    "menu": '<path d="M4 6h16M4 12h16M4 18h16"/>',
    "ext": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "briefcase": '<rect x="3" y="7" width="18" height="13" rx="2"/><path d="M9 7V5a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2M3 13h18"/>',
    "car": '<path d="M5 17h14v-5l-2-5H7l-2 5zM5 12h14"/><circle cx="8" cy="17" r="2"/><circle cx="16" cy="17" r="2"/>',
    "wrench": '<path d="M15 4a5 5 0 0 0-4.5 7L3 18.5 5.5 21l7.5-7.5A5 5 0 0 0 20 9l-3 1-2-2 1-3z"/>',
    "grid": '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/>',
    "target": '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/><circle cx="12" cy="12" r="1"/>',
    "save": '<path d="M5 3h11l3 3v13a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z"/><path d="M7 3v5h8V3M7 21v-7h10v7"/>',
    "question": '<circle cx="12" cy="12" r="9"/><path d="M9.5 9a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .9-1 1.5V14M12 17v.5"/>',
    "pause": '<circle cx="12" cy="12" r="9"/><path d="M10 9v6M14 9v6"/>',
    "id": '<rect x="2" y="5" width="20" height="14" rx="2"/><circle cx="8" cy="12" r="2.5"/><path d="M13 10h5M13 14h4"/>',
    "box": '<path d="M21 8 12 3 3 8v8l9 5 9-5z"/><path d="m3 8 9 5 9-5M12 13v8"/>',
    "accessibility": '<circle cx="12" cy="4" r="2"/><path d="M5 8h14M12 8v6M9 21l3-7 3 7"/>',
    "sitemap": '<rect x="9" y="2" width="6" height="5" rx="1"/><rect x="2" y="17" width="6" height="5" rx="1"/><rect x="16" y="17" width="6" height="5" rx="1"/><path d="M12 7v5M5 17v-5h14v5"/>',
    "megaphone": '<path d="M3 11v2a1 1 0 0 0 1 1h3l7 4V6L7 10H4a1 1 0 0 0-1 1z"/><path d="M18 9a3 3 0 0 1 0 6M7 14l1 5h3l-1-4"/>',
    "layers": '<path d="m12 3 9 5-9 5-9-5z"/><path d="m3 13 9 5 9-5"/>',
    "walk": '<circle cx="13" cy="4" r="2"/><path d="m9 21 3-7 3 3v5M8 12l3-4h3l2 4h3M11 8l-2 6"/>',
}


def ic(name, cls="", style=""):
    extra = (' class="i %s"' % cls) if cls else ' class="i"'
    st = (' style="%s"' % style) if style else ""
    return '<svg%s%s><use href="#i-%s"/></svg>' % (extra, st, name)


def sprite():
    parts = ['<symbol id="i-%s" viewBox="0 0 24 24">%s</symbol>' % (k, v) for k, v in ICONS.items()]
    return '<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>' + "".join(parts) + "</defs></svg>"


# ---------------------------------------------------------------------------
# Primitive components
# ---------------------------------------------------------------------------
def a(label, target=None, cls="", title=""):
    t = (' title="%s"' % esc(title)) if title else ""
    c = (' class="%s"' % cls) if cls else ""
    return '<a%s href="%s"%s>%s</a>' % (c, L(target), t, label)


def btn(label, target=None, kind="", icon=None, icon_r=None, size="", msg=None):
    cls = " ".join(x for x in ["btn", kind, size] if x)
    inner = (ic(icon) if icon else "") + ("<span>%s</span>" % label if label else "") + (ic(icon_r) if icon_r else "")
    m = (' data-msg="%s"' % esc(msg)) if msg else ""
    return '<a class="%s" href="%s"%s>%s</a>' % (cls, L(target), m, inner)


def menu_btn(label, items, kind="", size="", icon=None):
    """A button with a dropdown of (icon, label, target) items. None item = divider."""
    cls = " ".join(x for x in ["btn", kind, size] if x)
    rows = []
    for it in items:
        if it is None:
            rows.append("<hr>")
        else:
            i, lab, tgt = it
            rows.append('<a href="%s">%s%s</a>' % (L(tgt), ic(i), lab))
    head = (ic(icon) if icon else "") + "<span>%s</span>" % label + ic("chev-d")
    return '<div class="menu-wrap"><a class="%s" href="#" data-menu>%s</a><div class="menu">%s</div></div>' % (
        cls, head, "".join(rows))


def split_btn(label, target, items, kind="", size="", icon=None):
    """A button whose label navigates to `target` and whose arrow opens a dropdown of (icon, label, target) items."""
    cls = " ".join(x for x in ["btn", kind, size] if x)
    rows = "".join("<hr>" if it is None else '<a href="%s">%s%s</a>' % (L(it[2]), ic(it[0]), it[1]) for it in items)
    return ('<div class="menu-wrap split"><a class="%s" href="%s">%s<span>%s</span></a>'
            '<a class="%s caret" href="#" data-menu title="More options">%s</a><div class="menu">%s</div></div>') % (
        cls, L(target), ic(icon) if icon else "", label, cls, ic("chev-d"), rows)


def pill(text, color="gray", icon=None, cls=""):
    i = ic(icon) if icon else ""
    return '<span class="pill %s %s">%s%s</span>' % (color, cls, i, text)


STATUS_COLORS = {
    "Active": "green", "Completed": "green", "Paid": "green", "Claimed": "green", "Accepted": "green",
    "Converted": "green", "Approved": "green", "Signed": "green", "Current": "green", "Linked": "green",
    "Verified": "green", "Qualified": "purple", "Sent": "blue", "New": "blue", "In Progress": "blue",
    "In Process": "blue", "Open": "green", "Generated": "purple", "Draft": "gray", "Pending": "orange",
    "Partial": "orange", "On Hold": "red", "Not Linked": "orange", "Follow-up": "blue", "Expiring": "orange",
    "Expired": "red", "Inactive": "red", "Waiting": "orange", "Closed": "gray", "Not Proceeding": "red",
    "Not Required": "gray", "Pending Review": "yellow", "Not Validated": "gray", "Remained": "green",
}


def status(text, cls="wide"):
    return pill(text, STATUS_COLORS.get(text, "gray"), cls=cls)


def av(initials, cls=""):
    return '<span class="av %s">%s</span>' % (cls, initials)


def ib(icon, color="", cls=""):
    return '<span class="ib %s %s">%s</span>' % (color, cls, ic(icon))


def card(title=None, body="", icon=None, sub=None, acts="", cls="", color="", hcls="", bcls="", style=""):
    head = ""
    if title is not None:
        i = ib(icon, color) if icon else ""
        s = "<p>%s</p>" % sub if sub else ""
        ac = '<div class="acts">%s</div>' % acts if acts else ""
        head = '<div class="card-h %s">%s<div><h3>%s</h3>%s</div>%s</div>' % (hcls, i, title, s, ac)
    st = (' style="%s"' % style) if style else ""
    return '<section class="card %s"%s>%s<div class="card-b %s">%s</div></section>' % (cls, st, head, bcls, body)


def kv(rows, k=None, cls=""):
    st = (' style="--k:%s"' % k) if k else ""
    body = "".join("<dt>%s</dt><dd>%s</dd>" % (a_, b_) for a_, b_ in rows)
    return '<dl class="kv %s"%s>%s</dl>' % (cls, st, body)


def kv_cols(rows, n=3):
    return '<div class="kv-cols" style="--n:%d">%s</div>' % (
        n, "".join("<div><span>%s</span><b>%s</b></div>" % (k_, v_) for k_, v_ in rows))


def table(headers, rows, cls="", hrefs=None, foot=None, check=False, sel=None, checked=()):
    """checked: row indexes whose checkbox is ticked ("all" ticks every row and the header box)."""
    th = "".join("<th>%s</th>" % h for h in headers)
    if check:
        th = '<th style="width:28px"><input type="checkbox"%s></th>' % (" checked" if checked == "all" else "") + th
    out = []
    for i, r in enumerate(rows):
        attrs = ""
        if hrefs and i < len(hrefs) and hrefs[i]:
            attrs += ' data-href="%s"' % L(hrefs[i])
        if sel is not None and i == sel:
            attrs += ' class="sel"'
        tds = "".join("<td>%s</td>" % c for c in r)
        if check:
            on = (sel is not None and i == sel) or checked == "all" or i in (checked if checked != "all" else ())
            tds = '<td><input type="checkbox"%s></td>' % (" checked" if on else "") + tds
        out.append("<tr%s>%s</tr>" % (attrs, tds))
    tf = ""
    if foot:
        tf = "<tfoot><tr>%s</tr></tfoot>" % "".join("<td>%s</td>" % c for c in foot)
    return '<div class="tbl-wrap"><table class="tbl %s"><thead><tr>%s</tr></thead><tbody>%s</tbody>%s</table></div>' % (
        cls, th, "".join(out), tf)


def pager(text, pages=("1",), on="1", rows_per=None):
    ps = '<span>%s</span>' % ic("chev-l")
    for p in pages:
        ps += '<span class="%s">%s</span>' % ("on" if p == on else "", p)
    ps += '<span>%s</span>' % ic("chev-r")
    rp = ('<span class="sp"></span><span class="row">Rows per page %s</span>' % sel_(rows_per, w="70px")) if rows_per else '<span class="sp"></span>'
    return '<div class="pager"><span>%s</span>%s<div class="pages">%s</div></div>' % (text, rp, ps)


# --- form controls ---
def inp(value="", ph="", icon=None, icon_r=None, ro=False, pre=None, suf=None, w=None):
    st = (' style="width:%s"' % w) if w else ""
    p = '<span class="pre">%s</span>' % pre if pre else ""
    s = '<span class="suf">%s</span>' % suf if suf else ""
    i = ic(icon) if icon else ""
    ir = ic(icon_r) if icon_r else ""
    return '<div class="inp %s"%s>%s%s<input value="%s" placeholder="%s"%s>%s%s</div>' % (
        "ro" if ro else "", st, i, p, esc(value), esc(ph), " readonly" if ro else "", ir, s)


def sel_(value="Select", w=None, icon=None, ph=False):
    st = (' style="width:%s"' % w) if w else ""
    i = ic(icon) if icon else ""
    return '<div class="inp sel %s"%s>%s<span style="flex:1">%s</span>%s</div>' % (
        "ph" if ph else "", st, i, value, ic("chev-d"))


def date(value="", ph="dd/mm/yyyy", w=None):
    return inp(value, ph, icon_r="calendar", w=w)


def ta(value="", ph="", count=None, h=None):
    st = (' style="--h:%s"' % h) if h else ""
    c = '<span class="cnt">%s</span>' % count if count else ""
    return '<div class="ta"%s><textarea placeholder="%s">%s</textarea>%s</div>' % (st, esc(ph), esc(value), c)


def fld(label, control, req=False, opt=False, h=False, span=None, lw=None):
    r = ' <span class="req">*</span>' if req else ""
    o = ' <span class="opt">(optional)</span>' if opt else ""
    st = []
    if span:
        st.append("grid-column:span %d" % span)
    if lw:
        st.append("--lw:%s" % lw)
    s = (' style="%s"' % ";".join(st)) if st else ""
    return '<div class="fld %s"%s><label>%s%s%s</label>%s</div>' % ("h" if h else "", s, label, r, o, control)


def form(fields, cols="1fr 1fr 1fr"):
    return '<div class="form" style="--cols:%s">%s</div>' % (cols, "".join(fields))


def cbx(label, checked=False):
    return '<label class="cbx"><input type="checkbox"%s>%s</label>' % (" checked" if checked else "", label)


def radio(label, checked=False, name="r"):
    return '<label class="cbx"><input type="radio" name="%s"%s>%s</label>' % (name, " checked" if checked else "", label)


def choice(title, sub="", icon=None, on=False, icon_color="", target=None, radio_right=False):
    i = ('<span class="ib soft %s lg">%s</span>' % (icon_color, ic(icon))) if icon else ""
    rd = '<span class="rd"></span>'
    inner = (i + "<div><b>%s</b><small>%s</small></div>" % (title, sub) + rd) if radio_right else (
        rd + i + "<div><b>%s</b><small>%s</small></div>" % (title, sub))
    if target:
        return '<a class="choice %s" href="%s">%s</a>' % ("on" if on else "", L(target), inner)
    return '<div class="choice %s">%s</div>' % ("on" if on else "", inner)


def seg(options, on=None, icons=None):
    out = []
    for i, o in enumerate(options):
        icn = ic(icons[i]) if icons and icons[i] else ""
        out.append('<span class="%s">%s%s</span>' % ("on" if o == on else "", icn, o))
    return '<div class="seg">%s</div>' % "".join(out)


def callout(title, body="", kind="", icon="info"):
    t = "<b>%s</b>" % title if title else ""
    return '<div class="callout %s">%s<div>%s%s</div></div>' % (kind, ic(icon), t, body)


def sd(state):
    """Checklist status dot: done | prog | part | empty."""
    inner = ic("check") if state == "done" else ""
    return '<span class="sd %s">%s</span>' % (state if state != "empty" else "", inner)


def checklist(items, cls=""):
    """items: (state, title, sub, right)"""
    out = []
    for it in items:
        state, title = it[0], it[1]
        sub = it[2] if len(it) > 2 else ""
        right = it[3] if len(it) > 3 else ""
        s = "<small>%s</small>" % sub if sub else ""
        r = '<div class="r">%s</div>' % right if right else ""
        out.append("<li>%s<div>%s%s</div>%s</li>" % (sd(state), title, s, r))
    return '<ul class="chk %s">%s</ul>' % (cls, "".join(out))


def activity(items):
    """items: (icon, color, when, title, sub, who_initials, who_name)"""
    out = []
    for i, color, when, title, sub, ini, name in items:
        who = ('<span class="who">%s%s</span>' % (av(ini, "sm blue"), name)) if name else "<span></span>"
        out.append('<li><span class="ib soft %s">%s</span><span class="muted xs">%s</span><div><b>%s</b><small>%s</small></div>%s</li>' % (
            color, ic(i), when, title, sub, who))
    return '<ul class="act">%s</ul>' % "".join(out)


def stats(items, n=None):
    """items: (icon, color, label, value, sub)"""
    out = []
    for i, color, label, value, sub in items:
        out.append('<div class="stat %s"><span class="ib soft %s">%s</span><div><div class="l">%s</div><div class="v">%s</div><div class="s">%s</div></div></div>' % (
            color, color, ic(i), label, value, sub))
    return '<div class="stats" style="--n:%d">%s</div>' % (n or len(items), "".join(out))


def donut(segments, value, label, size=120, width=6):
    """segments: (amount, color). Returns svg donut with centered text."""
    total = sum(s[0] for s in segments) or 1
    off = 25.0
    circles = []
    for amt, color in segments:
        pct = amt / total * 100
        circles.append('<circle cx="21" cy="21" r="15.9155" fill="none" stroke="%s" stroke-width="%s" stroke-dasharray="%.2f %.2f" stroke-dashoffset="%.2f"/>' % (
            color, width, pct, 100 - pct, off))
        off -= pct
    return '<div class="donut" style="width:%dpx;height:%dpx"><svg viewBox="0 0 42 42" width="%d" height="%d">%s</svg><div class="c"><b>%s</b><small>%s</small></div></div>' % (
        size, size, size, size, "".join(circles), value, label)


def ring(pct, label, size=110, color="#0b5cff", width=5):
    return donut([(pct, color), (100 - pct, "#e5e9f2")], label, "", size, width)


def legend(items):
    """items: (color, label, value)"""
    return '<ul class="legend">%s</ul>' % "".join(
        '<li><span class="dot" style="background:%s"></span><span>%s</span><span>%s</span></li>' % (c, l_, v) for c, l_, v in items)


def hbars(items, maxv, width=160, lw="120px"):
    """items: (label, value, color, text)"""
    out = []
    for lab, v, color, text in items:
        out.append('<span>%s</span><span class="tr"><span class="bar" style="width:%dpx;background:%s"></span>%s</span>' % (
            lab, int(v / maxv * width), color, text))
    return '<div class="hbar" style="--lw:%s">%s</div>' % (lw, "".join(out))


def progress(pct, color="var(--primary)"):
    return '<span class="prog"><i style="width:%s%%;background:%s"></i></span>' % (pct, color)


def tabs(items, active, cls=""):
    """items: (label, count, target). target None = shown but not wired."""
    out = []
    for label, count, target in items:
        n = ' <span class="n">%s</span>' % count if count not in (None, "") else ""
        on = "on" if label == active else ""
        if target or on:
            out.append('<a class="%s" href="%s">%s%s</a>' % (on, L(target) if target else "#", label, n))
        else:
            out.append('<span class="t off" title="Not part of this prototype">%s%s</span>' % (label, n))
    return '<nav class="tabs %s">%s</nav>' % (cls, "".join(out))


def chips(items, on=None):
    """items: (icon, label, count)"""
    out = []
    for i, label, count in items:
        n = '<span class="n">%s</span>' % count if count not in (None, "") else ""
        out.append('<span class="chip %s">%s%s%s</span>' % ("on" if label == on else "", ic(i) if i else "", label, n))
    return '<div class="chips">%s</div>' % "".join(out)


def wiz(steps, current, under=False):
    """steps: (title, sub, target). Steps before `current` (1-based) are done."""
    out = []
    for i, (title, sub, target) in enumerate(steps, 1):
        state = "done" if i < current else ("cur" if i == current else "")
        num = ic("check") if state == "done" else str(i)
        s = "<small>%s</small>" % sub if sub else ""
        inner = '<span class="num">%s</span><div><b>%s</b>%s</div>' % (num, title, s)
        if target:
            out.append('<a class="%s" href="%s">%s</a>' % (state, L(target), inner))
        else:
            out.append('<span class="w %s">%s</span>' % (state, inner))
        if i < len(steps) and not under:
            out.append('<span class="line"></span>')
    return '<div class="wiz %s">%s</div>' % ("under" if under else "", "".join(out))


def estep(stages):
    """stages: (state, title, sub, target). state: done|cur|ok|no|todo."""
    out = []
    for state, title, sub, target in stages:
        if state == "done":
            d = ic("check")
        elif state == "cur":
            d = ic("minus")
        elif state == "ok":
            d = ic("check")
        elif state == "no":
            d = ic("x")
        else:
            d = ""
        s = "<small>%s</small>" % sub if sub else ""
        inner = '<span class="d">%s</span><div><b>%s</b>%s</div>' % (d, title, s)
        if target:
            out.append('<a class="%s" href="%s">%s</a>' % (state, L(target), inner))
        else:
            out.append('<span class="st %s">%s</span>' % (state, inner))
    return '<div class="estep">%s</div>' % "".join(out)


def crumbs(items):
    """items: (label, target); last item is the current page."""
    out = []
    for i, (label, target) in enumerate(items):
        if i == len(items) - 1:
            out.append("<b>%s</b>" % label)
        else:
            out.append('<a href="%s">%s</a>%s' % (L(target), label, ic("chev-r")))
    return '<div class="crumbs">%s</div>' % "".join(out)


def page_head(title, sub, icon="file", actions="", h2=None, round_icon=False):
    h = "<h2>%s</h2>" % h2 if h2 else ""
    return '<div class="ph"><div class="ph-ic %s">%s</div><div><h1>%s</h1>%s<p>%s</p></div><div class="actions">%s</div></div>' % (
        "round" if round_icon else "", ic(icon), title, h, sub, actions)


def g(cols, *children, cls=""):
    """Grid: each argument is one column, even when it holds several sibling elements."""
    return '<div class="g %s" style="--cols:%s">%s</div>' % (cls, cols, "".join('<div class="gc">%s</div>' % c for c in children))


def stack(*children):
    return '<div class="stack">%s</div>' % "".join(children)


def sect(title, sub="", icon=None, color="", acts=""):
    i = ib(icon, color) if icon else ""
    s = "<p>%s</p>" % sub if sub else ""
    return '<div class="sect-h">%s<div><h4>%s</h4>%s</div><span class="sp"></span>%s</div>' % (i, title, s, acts)


# ---------------------------------------------------------------------------
# Page shell
# ---------------------------------------------------------------------------
USERS = {
    "SC": ("Sarah Chen", "Care Manager"),
    "SD": ("Song Doan", "Finance Manager"),
}

NAV = [
    ("item", "dash", "home", "Dashboard", INDEX),
    ("sect", "PEOPLE"),
    ("item", "clients", "users", "Clients", CB_HOME),
    ("item", "enq", "user", "Enquiries", HOME),
    ("item", "cp", "handshake", "Care Partners", None),
    ("item", "workers", "worker", "Workers", None),
    ("item", "brokers", "broker", "Brokers / Intermediaries", None),
    ("item", "orgs", "building", "Suppliers / Organisations", None),
    ("sect", "BUSINESS"),
    ("item", "rel", "file", "Relationships & Agreements", M2_DASH),
    ("item", "est", "chart-box", "Estimates & Proposals", EST_HOME),
    ("item", "calc", "calc", "Calculator", CALC),
    ("item", "fund", "file-dollar", "Funding Plans", None),
    ("item", "sa", "clipboard", "Service Agreements", M2_DASH),
    ("sect", "SERVICES"),
    ("item", "cat", "list", "Service Catalogue", None),
    ("item", "ah", "heart-pulse", "Allied Health", None),
    ("item", "eq", "accessibility", "Equipment & AT", None),
    ("item", "tr", "car", "Transport", None),
    ("item", "hm", "home", "Home Modifications", None),
    ("sect", "OPERATIONS"),
    ("item", "tickets", "ticket", "Tickets", None),
    ("item", "roster", "calendar", "Roster & Workforce", None),
    ("item", "inv", "receipt", "Invoices & Claims", None),
    ("item", "contrib", "coins", "Client Contributions", None),
    ("sect", "REPORTS"),
    ("item", "rep", "report", "Reports & Insights", None),
    ("sect", "ADMIN"),
    ("item", "settings", "settings", "Settings", None),
]


def sidebar(active):
    out = ['<aside class="sidebar"><div class="brand"><div class="brand-logo">%s</div><div><b>ATS Pro Care</b><small>ATS Tech Zone</small></div></div><nav class="nav">' % ic("logo")]
    for entry in NAV:
        if entry[0] == "sect":
            chev = ic("chev-u") if entry[1] != "ADMIN" else ""
            out.append('<div class="nav-section">%s%s</div>' % (entry[1], chev))
            continue
        _, key, icon, label, target = entry
        badge = '<span class="badge">5</span>' if key == "tickets" else ""
        cls = "nav-item active" if key == active else "nav-item"
        out.append('<a class="%s" href="%s">%s%s%s</a>' % (cls, L(target), ic(icon), label, badge))
    out.append('</nav><div class="help"><div class="help-head">%s<div><b>Need help?</b><p>View user guide or contact support.</p></div></div><a class="btn" href="#">Contact Support</a></div></aside>' % ic("headset"))
    return "".join(out)


def topbar(user, search, timer=None, burger=False):
    """timer: seconds already on an active client interaction (shows the green timer chip)."""
    name, role = USERS[user]
    t = ""
    if timer is not None:
        t = '<span class="timer" data-timer="%d">%s Mary Smith · <b>%02d:%02d:%02d</b></span>' % (
            timer, ic("clock"), timer // 3600, timer % 3600 // 60, timer % 60)
    return ('<header class="topbar">%s<label class="search">%s<input type="search" placeholder="%s"></label>'
            '<span class="sp"></span>%s<a class="bell" href="#">%s<span>3</span></a>'
            '<div class="user">%s<div><b>%s</b><small>%s</small></div>%s</div>%s</header>') % (
        '<a class="burger" href="#">%s</a>' % ic("menu") if burger else "",
        ic("search"), esc(search), sel_("All Programs", w="170px"), ic("bell"), av(user), name, role, ic("chev-d"), t)


def document(title, body, png, body_cls="", extra_head="", extra_js=""):
    png = png or _current["png"]
    fab = '<a href="%s">%s Prototype map</a>' % (L(INDEX), ic("grid"))
    if png:
        fab += '<a href="%s" title="Open the original mockup image">%s Mockup</a>' % (L(png), ic("eye"))
    return """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>%s — ATS Pro Care prototype</title>
<meta name="source-image" content="%s">
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap" rel="stylesheet">
<link rel="stylesheet" href="%s">%s
</head>
<body class="%s">
%s
%s
<nav class="proto-fab">%s</nav>
<script src="%s"></script>%s
</body>
</html>
""" % (esc(html.unescape(title)), esc(png), L(CSS), extra_head, body_cls, sprite(), body, fab, L(JS), extra_js)


def shell(title, content, png, active=None, user="SD",
          search="Search clients, enquiries, services, documents...", extra_js="", timer=None, side=None, cls="", burger=False):
    """side: a pre-rendered sidebar (pages_client.sidebar_v) when the mockup draws its own; cls: extra content classes (density/zoom)."""
    body = (side or sidebar(active)) + '<main class="main">' + topbar(user, search, timer, burger) + \
        '<div class="content%s">' % (" " + cls if cls else "") + content + "</div></main>"
    return document(title, body, png, "shell", extra_js=extra_js)


def modal_page(title, content, png, full=False):
    return document(title, content, png, "modal-page full" if full else "modal-page")
