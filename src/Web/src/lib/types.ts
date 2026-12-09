// DTOs returned by the RentalPlatform API (JSON, enums as strings).

export const ISLANDS = ["KohPhangan", "KohSamui", "KohTao"] as const;
export type Island = (typeof ISLANDS)[number];

export const PROPERTY_TYPES = ["Room", "Studio", "Apartment", "House", "Villa", "Bungalow"] as const;
export type PropertyType = (typeof PROPERTY_TYPES)[number];

// Pets have their own explicit policy (PET_POLICIES); the old "PetsAllowed" amenity is not offered any more.
export const AMENITIES = [
  "Wifi",
  "AirConditioning",
  "Pool",
  "Kitchen",
  "WashingMachine",
  "Parking",
  "SeaView",
  "Workspace",
] as const;
export type Amenity = (typeof AMENITIES)[number] | "PetsAllowed";

export const PET_POLICIES = ["Ask", "Allowed", "NotAllowed"] as const;
export type PetPolicy = (typeof PET_POLICIES)[number];

export type ListingStatus = "Draft" | "PendingReview" | "Active" | "Paused" | "Archived" | "Hidden";

export interface ListingCard {
  id: string;
  title: string;
  propertyType: PropertyType;
  island: Island;
  priceMonthThb: number;
  minStayMonths: number;
  bedrooms: number;
  amenities: Amenity[];
  latitude: number;
  longitude: number;
  coverPhotoUrl: string | null;
  status: ListingStatus;
  petPolicy: PetPolicy;
  availableFrom: string | null;
  previousPriceMonthThb: number | null;
  /** Measured speed, when the owner gave one. */
  wifiSpeedMbps: number | null;
}

export interface Photo {
  id: string;
  url: string;
  sortOrder: number;
}

/** Moderator-only facts about a listing (null for everyone else). */
export interface ModerationState {
  deletedAt: string | null;
  deletedReason: string | null;
  suspendedAt: string | null;
}

export type NoteVisibility = "Internal" | "Owner" | "Public";

export interface AdminNote {
  id: string;
  listingId: string;
  text: string;
  visibility: NoteVisibility;
  authorName: string;
  createdAt: string;
}

export interface Account {
  id: string;
  email: string;
  displayName: string;
  createdAt: string;
  isModerator: boolean;
  bannedAt: string | null;
  banReason: string | null;
}

export interface AdminAction {
  id: string;
  actorName: string;
  kind: "BanUser" | "UnbanUser" | "DeleteListing" | "RestoreListing" | "AddNote" | "DeleteNote";
  targetId: string;
  subject: string;
  reason: string | null;
  at: string;
}

export interface ListingView {
  id: string;
  ownerId: string;
  ownerName: string;
  status: ListingStatus;
  hiddenReason: string | null;
  fraudFlags: string[];
  title: string;
  description: string;
  propertyType: PropertyType;
  priceMonthThb: number;
  depositThb: number;
  minStayMonths: number;
  bedrooms: number;
  bathrooms: number;
  areaM2: number | null;
  amenities: Amenity[];
  wifiSpeedMbps: number | null;
  island: Island;
  latitude: number;
  longitude: number;
  photos: Photo[];
  publishedAt: string | null;
  updatedAt: string;
  locationIsApproximate: boolean;
  petPolicy: PetPolicy;
  furnished: boolean;
  availableFrom: string | null;
  electricityIncluded: boolean;
  electricityRateThb: number | null;
  waterIncluded: boolean;
  internetIncluded: boolean;
  previousPriceMonthThb: number | null;
  owner: { id: string; name: string; memberSince: string; activeListings: number };
  /** Only for moderators. */
  moderation?: ModerationState | null;
}

export interface ListingInput {
  title: string;
  description: string;
  propertyType: PropertyType;
  priceMonthThb: number;
  depositThb: number;
  minStayMonths: number;
  bedrooms: number;
  bathrooms: number;
  areaM2: number | null;
  amenities: Amenity[];
  wifiSpeedMbps: number | null;
  island: Island;
  latitude: number;
  longitude: number;
  petPolicy: PetPolicy;
  furnished: boolean;
  availableFrom: string | null;
  electricityIncluded: boolean;
  electricityRateThb: number | null;
  waterIncluded: boolean;
  internetIncluded: boolean;
}

export interface Page<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface MapPin {
  id: string;
  latitude: number;
  longitude: number;
  priceMonthThb: number;
}

export interface Profile {
  id: string;
  email: string;
  emailConfirmed: boolean;
  displayName: string;
  phone: string | null;
  preferredLanguage: "en" | "ru" | "th";
  emailNotifications: boolean;
  lineNotifications: boolean;
  lineUserId: string | null;
  isModerator: boolean;
  interfaceStyle: InterfaceStyle;
}

/** The site's three looks (see app/themes.css). */
export type InterfaceStyle = "lagoon" | "notes" | "nomad";

export const INTERFACE_STYLES: { value: InterfaceStyle; name: string; description: string; swatches: string[] }[] = [
  { value: "lagoon", name: "Lagoon", description: "Light and airy, the map next to the results.", swatches: ["#0f766e", "#f6fafa", "#0f172a"] },
  { value: "notes", name: "Island Notes", description: "Magazine style: big photos and picks by area.", swatches: ["#143a2e", "#e0573a", "#ffffff"] },
  { value: "nomad", name: "Nomad", description: "Dense facts in a table, made for comparing.", swatches: ["#16181d", "#2448c9", "#f4f5f7"] },
];

export interface Message {
  id: string;
  conversationId: string;
  senderId: string;
  text: string;
  sentAt: string;
  readAt: string | null;
  /** Set for a photo message; then `text` is the caption (may be empty). */
  photoUrl: string | null;
}

export interface Conversation {
  id: string;
  listingId: string;
  listingTitle: string;
  otherUserId: string;
  otherUserName: string;
  iAmOwner: boolean;
  lastMessage: string | null;
  lastMessageAt: string;
  unreadCount: number;
}

export interface Viewing {
  id: string;
  listingId: string;
  tenantId: string;
  ownerId: string;
  proposedAt: string;
  note: string | null;
  status: "Pending" | "Confirmed" | "Declined" | "Cancelled";
  listingTitle: string;
  /** The tenant when you are the owner, the owner when you are the tenant. */
  otherUserName: string;
  conversationId: string | null;
}

export interface Report {
  id: string;
  listingId: string;
  listingTitle: string;
  isAutomatic: boolean;
  reason: string;
  comment: string | null;
  status: string;
  createdAt: string;
}

/** Human-readable labels for enum values. */
export const LABELS: Record<string, string> = {
  KohPhangan: "Koh Phangan",
  KohSamui: "Koh Samui",
  KohTao: "Koh Tao",
  AirConditioning: "Air conditioning",
  PetsAllowed: "Pets allowed",
  WashingMachine: "Washing machine",
  SeaView: "Sea view",
  PendingReview: "Waiting for review",
  Paused: "Rented / hidden",
  Wifi: "Wi-Fi",
  Ask: "Ask the owner",
  Allowed: "Pets welcome",
  NotAllowed: "No pets",
};

export const label = (value: string) => LABELS[value] ?? value;

export const formatThb = (value: number) => `฿${value.toLocaleString("en-US")}`;

/** "1 listing", "2 listings". */
export const plural = (count: number, word: string) => `${count} ${word}${count === 1 ? "" : "s"}`;

/** Unambiguous day-month-year dates (the audience is international). */
export const formatDate = (iso: string) =>
  new Date(iso).toLocaleDateString("en-GB", { day: "numeric", month: "short", year: "numeric" });

export const formatDateTime = (iso: string) =>
  new Date(iso).toLocaleString("en-GB", { day: "numeric", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit" });

/** Dates without a time (yyyy-mm-dd from the API) must not shift with the viewer's time zone. */
export const formatDay = (day: string) =>
  new Date(`${day}T00:00:00Z`).toLocaleDateString("en-GB", { day: "numeric", month: "short", year: "numeric", timeZone: "UTC" });

/** Areas tenants and owners know, to jump the map to the right place. */
export const AREAS: Record<Island, { name: string; lat: number; lon: number }[]> = {
  KohPhangan: [
    { name: "Thong Sala", lat: 9.711, lon: 99.989 },
    { name: "Srithanu", lat: 9.758, lon: 99.966 },
    { name: "Haad Rin", lat: 9.676, lon: 100.061 },
    { name: "Chaloklum", lat: 9.794, lon: 100.022 },
    { name: "Thong Nai Pan", lat: 9.783, lon: 100.067 },
  ],
  KohSamui: [
    { name: "Chaweng", lat: 9.53, lon: 100.061 },
    { name: "Lamai", lat: 9.465, lon: 100.045 },
    { name: "Bophut", lat: 9.556, lon: 100.027 },
    { name: "Maenam", lat: 9.571, lon: 99.996 },
  ],
  KohTao: [
    { name: "Mae Haad", lat: 10.09, lon: 99.828 },
    { name: "Sairee", lat: 10.1, lon: 99.826 },
    { name: "Chalok Baan Kao", lat: 10.066, lon: 99.833 },
  ],
};

export const ISLAND_VIEW: Record<Island, { lat: number; lon: number; zoom: number }> = {
  KohPhangan: { lat: 9.74, lon: 100.02, zoom: 11 },
  KohSamui: { lat: 9.5, lon: 100.0, zoom: 10.5 },
  KohTao: { lat: 10.095, lon: 99.835, zoom: 12.5 },
};
