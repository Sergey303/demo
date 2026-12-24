import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingSlotControllerGetTransport.metadata.generated.json";
import type { BookingSlotDto } from "../bookingslots/types/BookingSlotDto.generated";
export const bookingSlotControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingSlotControllerGetTransport = defineEndpointTransport<{ id: string; }, BookingSlotDto>(bookingSlotControllerGetTransportMetadata);
