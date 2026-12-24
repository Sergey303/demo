import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingControllerGetTransport.metadata.generated.json";
import type { BookingDto } from "../bookings/types/BookingDto.generated";
export const bookingControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingControllerGetTransport = defineEndpointTransport<{ id: string; }, BookingDto>(bookingControllerGetTransportMetadata);
