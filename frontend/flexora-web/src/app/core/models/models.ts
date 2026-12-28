export const addressKeys = ['addressLine', 'city', 'state', 'postalCode', 'country'] as const;
export const socialKeys = ['instagram', 'facebook', 'youTube', 'linkedIn', 'website'] as const;
export const days = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
export interface Hours {
  day: number;
  isClosed: boolean;
  openingTime: string | null;
  closingTime: string | null;
}
export interface Site {assignment?:{layout:string;colour:string}|null;
  categoryCode?: string;
  template: string;
  brandColor: string;
  headingFont: string;
  headline: string | null;
  tamilHeadline: string | null;
  tamilDescription: string | null;
  bannerUrl: string | null;
  name: string;
  slug: string;
  category: string;
  description: string | null;
  email: string | null;
  phone: string | null;
  whatsAppNumber: string | null;
  whatsAppUrl: string | null;
  logoUrl: string | null;
  galleryUrls: string[];
  address: Record<(typeof addressKeys)[number], string | null> | null;
  socialLinks: Record<(typeof socialKeys)[number], string | null> | null;
  timeZone: string;
  workingHours: Hours[];
}
export interface Profile {
  bannerId: string | null;
  categoryId: string;
  websiteEnabled: boolean;
  isPublished: boolean;
  galleryLimit: number;
  gallery: string[];
  logoMediaId: string | null;
  content: Site;
}
export interface Item {
  id: string;
  name: string;
  description: string | null;
  kind: string;
  price: number | null;
  imageUrl: string | null;
  isAvailable: boolean;
  isEnabled: boolean;
}
export interface Catalogue {
  limit: number;
  items: Item[];
}
export interface Enquiry {
  id: string;
  name: string;
  phone: string | null;
  email: string | null;
  message: string;
  itemName: string | null;
  status: string;
  createdAt: string;
}
export interface Inbox {
  items: Enquiry[];
  page: number;
  total: number;
  size: number;
}
