import { Address } from './address';

export interface User {
  id: string;
  username: string;
  isEmailVerified: boolean;
  firstName: string;
  lastName: string;
  bio: string;
  email: string;
  contactNumber: string;
  contactCountry?: string;
  address: Address | null;
  skills: string[];
  experiences: ExperienceDto[];
  projects: ProjectDto[];
}

export interface ExperienceDto {
  companyName: string;
  position: string;
  bulletPoints: string[];
  startDate: string;
  endDate: string | null;
  isPresent: boolean;
}

export interface ProjectDto {
  name: string;
  about: string;
  during: string;
  link: string;
}

export interface CreateUserRequest {
  username: string;
  firstname: string;
  lastname: string;
  email: string;
  password: string;
}

export interface CreateUserResponse {
  id: string;
}
