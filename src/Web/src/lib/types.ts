// DTOs returned by the RentalPlatform API (JSON, enums as strings).

export const ISLANDS = ["KohPhangan", "KohSamui", "KohTao"] as const;
export type Island = (typeof ISLANDS)[number];

export const PROPERTY_TYPES = ["Room", "Studio", "Apartment", "House", "Villa", "Bungalow"] as const;
export type PropertyType = (typeof PROPERTY_TYPES)[number];

export const AMENITIES = [
  "Wifi",
  "AirConditioning",
  "Pool",
  "PetsAllowed",
  "Kitchen",
  "WashingMachine",
  "Parking",
  "SeaView",
  "Workspace",
] as const;
export type Amenity = (typeof AMENITIES)[number];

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
}

export interface Photo {
  id: string;
  url: string;
  sortOrder: number;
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
}

export interface Message {
  id: string;
  conversationId: string;
  senderId: string;
  text: string;
  sentAt: string;
  readAt: string | null;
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
  Wifi: "Wi-Fi",
};

export const label = (value: string) => LABELS[value] ?? value;

export const formatThb = (value: number) => `฿${value.toLocaleString("en-US")}`;
