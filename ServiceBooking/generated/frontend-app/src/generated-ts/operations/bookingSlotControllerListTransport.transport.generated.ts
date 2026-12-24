import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingSlotControllerListTransport.metadata.generated.json";
import type { ListBookingSlotRequest } from "../bookingslots/types/ListBookingSlotRequest.generated";import type { ListBookingSlotResult } from "../bookingslots/types/ListBookingSlotResult.generated";
export const bookingSlotControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingSlotControllerListTransport = defineEndpointTransport<{ request: ListBookingSlotRequest; }, ListBookingSlotResult>(bookingSlotControllerListTransportMetadata);
