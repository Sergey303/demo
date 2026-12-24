import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingControllerListTransport.metadata.generated.json";
import type { ListBookingRequest } from "../bookings/types/ListBookingRequest.generated";import type { ListBookingResult } from "../bookings/types/ListBookingResult.generated";
export const bookingControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingControllerListTransport = defineEndpointTransport<{ request: ListBookingRequest; }, ListBookingResult>(bookingControllerListTransportMetadata);
