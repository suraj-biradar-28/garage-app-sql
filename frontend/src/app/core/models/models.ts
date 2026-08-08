export interface GarageCard {
  garageId: number;
  garageName: string;
  completedServices: number;
  rating: number;
  availableCapacity: number;
  totalCapacity: number;
  distanceKm: number;
  estimatedMinutes: number;
  phone: string;
  isFull: boolean;
  callInitiated: boolean;
  canBook: boolean;
  activeBookingId: number | null;
}

export type BookingStatus =
  | 'CALL_INITIATED' | 'BOOKED' | 'ON_THE_WAY' | 'ARRIVED'
  | 'ENGAGED' | 'SERVICE_COMPLETED' | 'CANCELLED';

export interface BookingResponse {
  bookingId: number;
  bookingNumber: string;
  status: BookingStatus;
  garage: { name: string; latitude: number; longitude: number; phone: string };
  navigation: { distanceKm: number; estimatedMinutes: number };
}

export interface TrackResponse {
  bookingId: number;
  status: BookingStatus;
  garageLatitude: number;
  garageLongitude: number;
  customerLatitude?: number;
  customerLongitude?: number;
  distanceKm: number;
  estimatedMinutes: number;
}

export interface CallResponse {
  callInitiated: boolean;
  canBook: boolean;
}

export interface AuthResponse {
  token: string;
  userId: number;
  name: string;
  role: 'Customer' | 'GarageOwner' | 'Admin';
}

export interface OwnerSlot {
  slotId: number;
  slotNumber: number;
  status: 'FREE' | 'RESERVED' | 'ENGAGED';
  bookingId: number | null;
  customerName: string | null;
  bookingNumber: string | null;
  bookingStatus: string | null;
}

export interface GarageDashboard {
  garageId: number;
  garageName: string;
  slots: OwnerSlot[];
  available: number;
  engaged: number;
  total: number;
}

export interface GarageDetail {
  garageId: number;
  garageName: string;
  phone: string;
  address: string;
  city: string;
  state: string;
  pincode: string;
  latitude: number;
  longitude: number;
  completedServices: number;
  averageRating: number;
  isApproved: boolean;
  isActive: boolean;
  isOpen: boolean;
  ownerName: string;
  createdAt: string;
}

export interface AdminStats {
  totalGarages: number;
  activeGarages: number;
  totalCustomers: number;
  todaysBookings: number;
  activeServices: number;
  completedServices: number;
  averageRating: number;
}

export interface AdminGarageRow {
  garageId: number;
  garageName: string;
  ownerName: string;
  city: string;
  isApproved: boolean;
  isActive: boolean;
  isOpen: boolean;
  averageRating: number;
  completedServices: number;
}

export interface AdminUserRow {
  userId: number;
  name: string;
  email: string;
  phone: string;
  role: string;
  isActive: boolean;
}

export interface AdminBookingRow {
  bookingId: number;
  bookingNumber: string;
  customerName: string;
  garageName: string;
  status: string;
  bookedAt: string;
}
